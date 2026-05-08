using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace STOMS.Service.Services.Implementations
{
    public class AttendanceService : CrudService<Attendance, AttendanceBM>, IAttendanceService
    {
        private readonly IMapper _mapper;
        private readonly INotificationService _notificationService;

        public AttendanceService(IUnitOfWork unitOfWork, IMapper mapper, INotificationService notificationService)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _notificationService = notificationService;
        }

        protected override IEntityRepository<Attendance> GetRepository()
            => UnitOfWork.AttendanceRepository;

        public override async Task<PagedResult<AttendanceBM>> GetPagedFilteredAsync(
            AttendanceBM filter,
            int pageNumber,
            int pageSize)
        {
            if (pageNumber <= 0) pageNumber = 1;
            if (pageSize <= 0) pageSize = 10;

            var repoFilter = _mapper.Map<Attendance>(filter);
            var teamId = filter.TeamId;

            var (entities, total) = await UnitOfWork.AttendanceRepository.GetPagedWithDetailsAsync(
                repoFilter,
                pageNumber,
                pageSize,
                teamId);

            var items = _mapper.Map<IReadOnlyList<AttendanceBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<AttendanceBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }

        public async Task DelegateAttendanceAsync(long sessionId, long delegateToMemberId, long previousAttendanceByMemberId, long actingMemberId)
        {
            if (sessionId <= 0)
                throw new ArgumentException("Mã buổi không hợp lệ");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new NotFoundException("Buổi này không tồn tại");

            if (delegateToMemberId <= 0)
                throw new ArgumentException("Mã thành viên được uỷ quyền không hợp lệ");

            if (previousAttendanceByMemberId <= 0)
                throw new ArgumentException("Mã thành viên điểm danh trước đó không hợp lệ");

            var actingMember = await UnitOfWork.MemberRepository.GetByIdAsync(actingMemberId);
            if (actingMember == null)
                throw new ArgumentException("Không tìm thấy thông tin Trưởng nhóm");

            if (actingMember.User.RoleId != (short)StaffRole.TeamLeader)
                throw new ArgumentException("Chỉ Trưởng nhóm mới có quyền uỷ quyền");


            var delegateMember = await UnitOfWork.MemberRepository.GetByIdAsync(delegateToMemberId);
            if (delegateMember == null)
                throw new NotFoundException("Thành viên được uỷ quyền không tồn tại");

            var previousAttendanceByMember = await UnitOfWork.MemberRepository.GetByIdAsync(previousAttendanceByMemberId);
            if (previousAttendanceByMember == null)
                throw new NotFoundException("Thành viên điểm danh trước đó không tồn tại");

            if (!actingMember.TeamId.HasValue)
                throw new ArgumentException("Trưởng nhóm chưa thuộc nhóm quản lý nào");

            if (delegateMember.TeamId != actingMember.TeamId)
                throw new ArgumentException("Thành viên không cùng nhóm với Trưởng nhóm");

            if (previousAttendanceByMember.TeamId != actingMember.TeamId)
                throw new ArgumentException("Thành viên điểm danh trước đó không cùng nhóm với Trưởng nhóm");
            string requestCode = session.Request?.RequestCode ?? "";
            string sessionType = session.SubjectSessionId.HasValue
                     ? "Buổi học"
                     : session.EventSessionId.HasValue
                         ? "Buổi sự kiện"
                         : "Buổi";
            var now = VietnamTimeHelper.Now();
            if (now >= session.EndAt)
                throw new ArgumentException($"Chỉ được uỷ quyền trước khi {sessionType.ToLower()} chưa kết thúc");

            // Lấy toàn bộ Attendance trong session, sau đó chỉ chuyển quyền theo AttendanceByMemberId == previousAttendanceByMemberId.
            var attendances = await UnitOfWork.AttendanceRepository.GetAllAsync(
                predicate: a => a.SessionId == sessionId);

            if (!attendances.Any())
                throw new NotFoundException($"Không có bảng điểm danh trong {sessionType.ToLower()} này");

            

            string sessionText = $"{sessionType.ToLower()} thứ {session.SessionNo}" +
                                 (string.IsNullOrEmpty(requestCode) ? "" : $" (yêu cầu {requestCode})");

            // Lấy danh sách người đang giữ quyền trước đó (trong session)
            var previousDelegates = attendances
                .Where(a => a.AttendanceByMemberId.HasValue)
                .Select(a => a.AttendanceByMemberId!.Value)
                .Distinct()
                .ToList();

            // Chỉ chuyển quyền đối với những Attendance mà "người điểm danh trước đó" đang phụ trách trong session này
            var attendancesToDelegate = attendances
                .Where(a => a.AttendanceByMemberId == previousAttendanceByMemberId)
                .ToList();

            if (!attendancesToDelegate.Any())
                throw new UnauthorizedAccessException("Thành viên điểm danh trước đó hiện không có quyền điểm danh trong buổi này.");

            // CHẶN SPAM
            bool noChange = attendancesToDelegate.All(a => a.AttendanceByMemberId == delegateToMemberId);
            if (noChange)
                return;


            // CASE 2: RECLAIM
            if (actingMemberId == delegateToMemberId)
            {
                // Thu hồi quyền: chỉ thu hồi những Attendance mà previousAttendanceByMemberId đang phụ trách
                foreach (var att in attendancesToDelegate)
                {
                    att.AttendanceByMemberId = actingMemberId;
                    UnitOfWork.AttendanceRepository.Update(att);
                }


                // AUDIT
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    actingMember.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Attendance,
                    "DELEGATE_ATTENDANCE",
                    $"Trưởng nhóm {actingMember.FullName} đã thu hồi quyền điểm danh tại {sessionText}",
                    sessionId
                );
                await UnitOfWork.SaveChangesAsync();
                try
                {
                    // NOTI cho leader
                    //await _notificationService.SendPushToMembersAsync(
                    //    new List<long> { actingMemberId },
                    //    "ATTENDANCE",
                    //    "Đã lấy lại quyền điểm danh",
                    //    $"Bạn đã lấy lại quyền điểm danh tại {sessionText}."
                    //);

                    // NOTI cho người bị thu hồi (trừ chính leader)
                    var affectedMembers = previousDelegates
                  .Where(id => id != delegateToMemberId && id != actingMemberId)
                  .Distinct()
                  .ToList();

                    if (affectedMembers.Any())
                    {
                        await _notificationService.SendPushToMembersAsync(
                            affectedMembers,
                            "ATTENDANCE",
                            "Bị thu hồi quyền điểm danh",
                            $"Quyền điểm danh của bạn tại {sessionText} đã bị thu hồi bởi {actingMember.FullName}."
                        );
                    }
                }
                catch { }
            }
            else
            {
                // 🟢 CASE 1: DELEGATE

                //var delegateMember = await UnitOfWork.MemberRepository.GetByIdAsync(delegateToMemberId);
                //if (delegateMember == null)
                //    throw new ArgumentException("Thành viên được uỷ quyền không tồn tại");

                //if (delegateMember.TeamId != actingMember.TeamId)
                //    throw new ArgumentException("Thành viên không cùng nhóm với Trưởng nhóm");


                var hasAttendance = await UnitOfWork.AttendanceRepository
                    .HasAttendanceForMemberInSessionAsync(sessionId, delegateToMemberId);

                if (!hasAttendance)
                    throw new ArgumentException(
                       $"Thành viên được uỷ quyền phải có bản ghi điểm danh trong {sessionType.ToLower()} này.");

                foreach (var att in attendancesToDelegate)
                {
                    att.AttendanceByMemberId = delegateToMemberId;
                    UnitOfWork.AttendanceRepository.Update(att);
                }


                //  AUDIT
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    actingMember.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Attendance,
                    "DELEGATE_ATTENDANCE",
                    $"Trưởng nhóm {actingMember.FullName} đã uỷ quyền điểm danh từ {previousAttendanceByMember.FullName} sang {delegateMember.FullName} tại {sessionText}",
                    sessionId
                );
                await UnitOfWork.SaveChangesAsync();
                try
                {
                    // NOTI người được uỷ quyền
                    await _notificationService.SendPushToMembersAsync(
                        new List<long> { delegateToMemberId },
                        "ATTENDANCE",
                        "Được uỷ quyền điểm danh",
                        $"Bạn đã được ủy quyền điểm danh cho {sessionText}. " +
                        $"Người ủy quyền: {actingMember.FullName}. Vui lòng thực hiện điểm danh đúng thời gian."
                    );

                    // NOTI leader
                    //await _notificationService.SendPushToMembersAsync(
                    //    new List<long> { actingMemberId },
                    //    "ATTENDANCE",
                    //    "Đã uỷ quyền điểm danh",
                    //    $"Bạn đã ủy quyền điểm danh cho {delegateMember.FullName} tại {sessionText}."
                    //);

                    // NOTI người bị mất quyền (trừ delegate mới)
                   var affectedMembers = previousDelegates
                    .Where(id => id != delegateToMemberId && id != actingMemberId)
                    .Distinct()
                    .ToList();

                    if (affectedMembers.Any())
                    {
                        await _notificationService.SendPushToMembersAsync(
                            affectedMembers,
                            "ATTENDANCE",
                            "Bị thay đổi quyền điểm danh",
                            $"Quyền điểm danh của bạn tại {sessionText} đã được chuyển sang {delegateMember.FullName}."
                        );
                    }
                }
                catch { }
            }
        }

        public async Task<(IReadOnlyList<AttendanceBM> CheckedIn, IReadOnlyList<long> SkippedAttendanceIds)> CheckInBatchAsync(
            long sessionId,
            IReadOnlyList<(long AttendanceId, string? Note)> items,
            string? imgUrl,
            long actingMemberId)
        {
            var (session, allAttendances) =
                await ValidateBatchAsync(sessionId, items.Select(x => x.AttendanceId).ToList(), actingMemberId);

            var now = VietnamTimeHelper.Now();
            var checkedIn = new List<AttendanceBM>();
            var skipped = new List<long>();

            foreach (var (attendanceId, note) in items)
            {
                var attendance = allAttendances.FirstOrDefault(a => a.AttendanceId == attendanceId);
                if (attendance == null) continue;

                // Đã check-in rồi → bỏ qua
                if (attendance.CheckinAt.HasValue)
                {
                    skipped.Add(attendanceId);
                    continue;
                }

                attendance.CheckinAt = now;
                if (!string.IsNullOrWhiteSpace(note))
                    attendance.Note = note;
                if (!string.IsNullOrWhiteSpace(imgUrl))
                    attendance.Imgcheckin = imgUrl;

                UnitOfWork.AttendanceRepository.Update(attendance);
                checkedIn.Add(_mapper.Map<AttendanceBM>(attendance));
            }

            if (checkedIn.Count > 0)
            {
                var actingMember = await UnitOfWork.MemberRepository.GetByIdAsync(actingMemberId)
                    ?? throw new NotFoundException("Không tìm thấy thành viên thực hiện.");
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    actingMember.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Attendance,
                    "CHECK_IN",
                    $"{actingMember.FullName ?? "Unknown"} đã check-in {checkedIn.Count} thành viên " +
                    $"(AttendanceId: {string.Join(", ", checkedIn.Select(x => x.AttendanceId))}) " +
                    $"tại buổi {session.SessionNo} - {session.Request?.RequestCode}",
                    sessionId);
            }

            await UnitOfWork.SaveChangesAsync();
            return (checkedIn, skipped);
        }

        public async Task<(IReadOnlyList<AttendanceBM> CheckedOut, IReadOnlyList<long> NotCheckedInAttendanceIds)> CheckOutBatchAsync(
            long sessionId,
            IReadOnlyList<(long AttendanceId, string? Note)> items,
            string? imgUrl,
            long actingMemberId)
        {
            var (session, allAttendances) =
                await ValidateBatchAsync(sessionId, items.Select(x => x.AttendanceId).ToList(), actingMemberId);

            var now = VietnamTimeHelper.Now();
            var checkedOut = new List<AttendanceBM>();
            var notCheckedIn = new List<long>();

            foreach (var (attendanceId, note) in items)
            {
                var attendance = allAttendances.FirstOrDefault(a => a.AttendanceId == attendanceId);
                if (attendance == null) continue;

                if (!attendance.CheckinAt.HasValue)
                {
                    notCheckedIn.Add(attendanceId);
                    continue;
                }

                attendance.CheckoutAt = now;
                if (!string.IsNullOrWhiteSpace(note))
                    attendance.Note = note;
                if (!string.IsNullOrWhiteSpace(imgUrl))
                    attendance.Imgcheckout = imgUrl;

                UnitOfWork.AttendanceRepository.Update(attendance);
                checkedOut.Add(_mapper.Map<AttendanceBM>(attendance));
            }

            if (checkedOut.Count > 0)
            {
                var actingMember = await UnitOfWork.MemberRepository.GetByIdAsync(actingMemberId)
                    ?? throw new NotFoundException("Không tìm thấy thành viên thực hiện.");
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    actingMember.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Attendance,
                    "CHECK_OUT",
                    $"{actingMember.FullName ?? "Unknown"} đã check-out {checkedOut.Count} thành viên " +
                    $"(AttendanceId: {string.Join(", ", checkedOut.Select(x => x.AttendanceId))}) " +
                    $"tại buổi {session.SessionNo} - {session.Request?.RequestCode}",
                    sessionId);
            }

            await UnitOfWork.SaveChangesAsync();
            return (checkedOut, notCheckedIn);
        }

        public async Task<AttendanceBM> ResetAttendanceAsync(long attendanceId, bool isCheckIn, string? note, long actingMemberId)
        {
            if (attendanceId <= 0)
                throw new ArgumentException("Mã điểm danh không hợp lệ.");

            var attendance = await UnitOfWork.AttendanceRepository.GetByIdAsync(attendanceId);
            if (attendance == null)
                throw new NotFoundException("Bản ghi điểm danh không tồn tại.");

            // Không cho phép sửa/huỷ điểm danh nếu request của session đã Completed
            var session = await UnitOfWork.SessionRepository.GetByIdAsync(attendance.SessionId);
            if (session == null)
                throw new NotFoundException("Buổi của bản ghi điểm danh không tồn tại.");
            var today = VietnamTimeHelper.Now().Date;
            if (today > session.EndAt.Date)
                throw new UnauthorizedAccessException("Không thể sửa xác nhận tham gia vì buổi này đã qua ngày kết thúc.");

            if (attendance.AttendanceByMemberId != actingMemberId)
                throw new UnauthorizedAccessException("Bạn không có quyền huỷ điểm danh này.");

            string actionLog;

            if (isCheckIn)
            {
                if (!attendance.CheckinAt.HasValue)
                    throw new ArgumentException("Bản ghi này chưa được check-in.");

                attendance.CheckinAt = null;
                attendance.Imgcheckin = null;
                attendance.CheckoutAt = null;
                attendance.Imgcheckout = null;
                actionLog = "RESET_CHECKIN";
            }
            else
            {
                if (!attendance.CheckoutAt.HasValue)
                    throw new ArgumentException("Bản ghi này chưa được check-out.");

                attendance.CheckoutAt = null;
                attendance.Imgcheckout = null;
                actionLog = "RESET_CHECKOUT";
            }

            if (note != null)
                attendance.Note = note;

            UnitOfWork.AttendanceRepository.Update(attendance);

            var actingMember = await UnitOfWork.MemberRepository.GetByIdAsync(actingMemberId);
            if (actingMember == null)
                throw new NotFoundException("Không tìm thấy thành viên thực hiện.");
            var actionLabel = isCheckIn ? "check-in" : "check-out";
            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                actingMember.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                (short)AuditEntityType.Attendance,
                actionLog,
                $"{actingMember?.FullName ?? "Unknown"} đã huỷ {actionLabel} " +
                $"(AttendanceId: {attendanceId}) tại buổi {attendance.SessionId}",
                attendance.SessionId);

            await UnitOfWork.SaveChangesAsync();
            return _mapper.Map<AttendanceBM>(attendance);
        }

        /// <summary>
        /// Validate chung cho CheckIn/CheckOut: kiểm tra session, attendanceIds hợp lệ,
        /// và actingMemberId có quyền điểm danh tất cả các attendance đó không.
        /// </summary>
        private async Task<(Session Session, IReadOnlyList<Attendance> AllAttendances)>
            ValidateBatchAsync(
                long sessionId,
                IReadOnlyList<long> attendanceIds,
                long actingMemberId)
        {
            if (sessionId <= 0)
                throw new ArgumentException("Buổi điểm danh không hợp lệ");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new NotFoundException("Buổi điểm danh này không tồn tại");

            var today = VietnamTimeHelper.Now().Date;
            if (today > session.EndAt.Date)
                throw new UnauthorizedAccessException("Không thể xác nhận tham gia vì buổi này đã qua ngày kết thúc.");

            if (attendanceIds.Count == 0)
                throw new ArgumentException("Danh sách điểm danh không được rỗng");

            if (attendanceIds.Any(id => id <= 0))
                throw new ArgumentException("Danh sách chứa mã điểm danh không hợp lệ");

            var duplicateIds = attendanceIds
                .GroupBy(id => id)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();
            if (duplicateIds.Any())
                throw new ArgumentException("Danh sách chứa mã điểm danh bị trùng");

            // Lấy toàn bộ attendance của session để validate
            var allAttendances = await UnitOfWork.AttendanceRepository.GetAllAsync(
                predicate: a => a.SessionId == sessionId);

            var sessionAttendanceIds = allAttendances
                .Select(a => a.AttendanceId)
                .ToHashSet();

            // Kiểm tra tất cả attendanceId gửi lên có thuộc session này không
            var notInSession = attendanceIds.Where(id => !sessionAttendanceIds.Contains(id)).ToList();
            if (notInSession.Any())
                throw new NotFoundException("Có bản ghi điểm danh không thuộc buổi này.");

            // Kiểm tra actingMemberId có quyền điểm danh TẤT CẢ các attendance gửi lên không
            var unauthorizedIds = attendanceIds
                .Where(id =>
                {
                    var att = allAttendances.First(a => a.AttendanceId == id);
                    return att.AttendanceByMemberId != actingMemberId;
                })
                .ToList();

            if (unauthorizedIds.Any())
                throw new UnauthorizedAccessException(
                    $"Bạn không có quyền điểm danh cho các bản ghi: {string.Join(", ", unauthorizedIds)}");

            return (session, allAttendances);
        }
    }
}
