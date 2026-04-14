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

        public async Task DelegateAttendanceAsync(long sessionId, long delegateToMemberId, long actingMemberId)
        {
            if (sessionId <= 0)
                throw new ArgumentException("Mã buổi không hợp lệ");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new NotFoundException("Buổi này không tồn tại");

         

            if (delegateToMemberId <= 0)
                throw new ArgumentException("Mã thành viên được uỷ quyền không hợp lệ");

            var actingMember = await UnitOfWork.MemberRepository.GetByIdAsync(actingMemberId);
            if (actingMember == null)
                throw new ArgumentException("Không tìm thấy thông tin Trưởng nhóm");

            if (actingMember.User.RoleId != (short)StaffRole.TeamLeader)
                throw new ArgumentException("Chỉ Trưởng nhóm mới có quyền uỷ quyền");


            var delegateMember = await UnitOfWork.MemberRepository.GetByIdAsync(delegateToMemberId);
            if (delegateMember == null)
                throw new NotFoundException("Thành viên được uỷ quyền không tồn tại");

            if (!actingMember.TeamId.HasValue)
                throw new ArgumentException("Trưởng nhóm chưa thuộc nhóm quản lý nào");

            if (delegateMember.TeamId != actingMember.TeamId)
                throw new ArgumentException("Thành viên không cùng nhóm với Trưởng nhóm");
            string requestCode = session.Request?.RequestCode ?? "";
            string sessionType = session.SubjectSessionId.HasValue
                     ? "Buổi học"
                     : session.EventSessionId.HasValue
                         ? "Buổi sự kiện"
                         : "Buổi";
            var now = VietnamTimeHelper.Now();
            if (now >= session.EndAt)
                throw new ArgumentException($"Chỉ được uỷ quyền trước khi {sessionType.ToLower()} chưa kết thúc");

            long teamId = actingMember.TeamId.Value;

            var attendances = await UnitOfWork.AttendanceRepository
                .GetAttendancesBySessionAndTeamAsync(sessionId, teamId);
          
            if (!attendances.Any())
                throw new NotFoundException($"Không có bảng điểm danh của nhóm trong {sessionType.ToLower()} này");

            

            string sessionText = $"{sessionType.ToLower()} thứ {session.SessionNo}" +
                                 (string.IsNullOrEmpty(requestCode) ? "" : $" (yêu cầu {requestCode})");

            // Lấy danh sách người đang giữ quyền trước đó
            var previousDelegates = attendances
             .Where(a => a.AttendanceByMemberId.HasValue)
             .Select(a => a.AttendanceByMemberId!.Value)
             .Distinct()
             .ToList();

            // CHẶN SPAM
            bool noChange = attendances.All(a => a.AttendanceByMemberId == delegateToMemberId);
            if (noChange)
                return;


            // CASE 2: RECLAIM
            if (actingMemberId == delegateToMemberId)
            {
                foreach (var att in attendances)
                {
                    att.AttendanceByMemberId = actingMemberId;
                }


                // AUDIT
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    actingMember.UserId,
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

                foreach (var att in attendances)
                {
                    att.AttendanceByMemberId = delegateToMemberId;
                }


                //  AUDIT
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    actingMember.UserId,
                    (short)AuditEntityType.Attendance,
                    "DELEGATE_ATTENDANCE",
                    $"Trưởng nhóm {actingMember.FullName} đã uỷ quyền điểm danh cho {delegateMember.FullName} tại {sessionText}",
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

        public async Task<(IReadOnlyList<AttendanceBM> CheckedIn, IReadOnlyList<long> SkippedMemberIds)> CheckInBatchAsync(
            long sessionId,
            IReadOnlyList<(long MemberId, string? Note)> items,
            long actingMemberId,
            string? imgCheckinUrl = null)
        {
          
            if (sessionId <= 0)
                throw new ArgumentException("Buổi điểm danh không hợp lệ");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new NotFoundException("Buổi điểm danh này không tồn tại");

            //if (items == null)
            //    throw new ArgumentException("Danh sách điểm danh không được rỗng");

            //if (!items.Any())
            //    throw new ArgumentException("Danh sách điểm danh không được rỗng");
            if (items.Any(x => x.MemberId <= 0))
                throw new ArgumentException("Danh sách chứa mã thành viên không hợp lệ");

            var duplicateIds = items
            .GroupBy(x => x.MemberId)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

            if (duplicateIds.Any())
                throw new ArgumentException(
                    "Danh sách chứa thành viên bị trùng mã với nhau");

          

            var allAttendances = await UnitOfWork.AttendanceRepository.GetAllAsync(
               predicate: a => a.SessionId == sessionId);
            var sessionMemberIds = allAttendances
                .Select(a => a.MemberId)
                .Distinct()
                .ToList();
            var requestedMemberIds = items.Where(x => x.MemberId > 0).Select(x => x.MemberId).Distinct().ToHashSet();
            
            var existingMemberIds = (await UnitOfWork.MemberRepository.GetAllAsync(
    m => requestedMemberIds.Contains(m.MemberId)))
    .Select(m => m.MemberId)
    .ToHashSet();

            var notExistMembers = requestedMemberIds
                .Where(id => !existingMemberIds.Contains(id))
                .ToList();

            if (notExistMembers.Any())
                throw new NotFoundException("Có thành viên không tồn tại trong hệ thống");

            if (items.Any(x => x.Note != null && string.IsNullOrWhiteSpace(x.Note)))
                throw new ArgumentException("Ghi chú không hợp lệ");
            if (items.Any(x => x.Note != null && x.Note.Length > 255))
                throw new ArgumentException("Ghi chú không được vượt quá 255 ký tự");

            var notInSession = requestedMemberIds.Where(id => !sessionMemberIds.Contains(id)).ToList();
            if (notInSession.Any())
                throw new NotFoundException("Có thành viên không có trong danh sách điểm danh của buổi này.");

            var isResponsible = await UnitOfWork.AttendanceRepository.CountAsync(a =>
                a.SessionId == sessionId && a.AttendanceByMemberId == actingMemberId) > 0;
            if (!isResponsible)
                throw new UnauthorizedAccessException("Bạn không có quyền điểm danh cho buổi này");
            // Member trong session do mình phụ trách nhưng không nằm trong request → coi như trốn về, set CheckinAt = null
            var attendancesUnderActing = allAttendances.Where(a => a.AttendanceByMemberId == actingMemberId).ToList();
            foreach (var att in attendancesUnderActing)
            {
                bool changed = false; // reset mỗi vòng

                if (!requestedMemberIds.Contains(att.MemberId) && att.CheckinAt.HasValue)
                {
                    att.CheckinAt = null;
                    changed = true;
                    if (att.CheckoutAt.HasValue)
                    {
                        att.CheckoutAt = null;
                        changed = true;
                    }
                }
                if (changed)
                {
                    UnitOfWork.AttendanceRepository.Update(att);
                }
            }
           


            var now = VietnamTimeHelper.Now();
            var checkedIn = new List<AttendanceBM>();
            var skippedMemberIds = new List<long>();

            foreach (var (memberId, note) in items)
            {
                if (memberId <= 0) continue;

                var attendance = allAttendances
                    .FirstOrDefault(a => a.MemberId == memberId);

                if (attendance == null)
                    continue;
                if (!attendance.AttendanceByMemberId.HasValue ||
                    attendance.AttendanceByMemberId.Value != actingMemberId)
                    continue;
                if (attendance.CheckinAt.HasValue)
                {
                    // vẫn cho update note
                    if (!string.IsNullOrWhiteSpace(note))
                    {
                        attendance.Note = note;
                        UnitOfWork.AttendanceRepository.Update(attendance);
                    }

                    skippedMemberIds.Add(memberId);
                    continue;
                }

                attendance.CheckinAt = now;
                if (!string.IsNullOrWhiteSpace(note))
                    attendance.Note = note;
                if (!string.IsNullOrWhiteSpace(imgCheckinUrl))
                    attendance.Imgcheckin = imgCheckinUrl;
                UnitOfWork.AttendanceRepository.Update(attendance);
                checkedIn.Add(_mapper.Map<AttendanceBM>(attendance));
            }
            if (checkedIn.Count > 0)
            {
                var actingMember = await UnitOfWork.MemberRepository.GetByIdAsync(actingMemberId);

                var memberIds = checkedIn.Select(x => x.MemberId);

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    actingMember.UserId,
                    (short)AuditEntityType.Attendance,
                    "CHECK_IN",
                    $"{actingMember?.FullName ?? "Unknown"} đã check-in {checkedIn.Count} thành viên (MemberId: {string.Join(", ", memberIds)}) tại buổi {session.SessionNo} - {session.Request?.RequestCode}",
                    sessionId
                );
            }
            await UnitOfWork.SaveChangesAsync();

            return (checkedIn, skippedMemberIds);
        }

        public async Task<(IReadOnlyList<AttendanceBM> CheckedOut, IReadOnlyList<long> NotCheckedInMemberIds)> CheckOutBatchAsync(
            long sessionId,
            IReadOnlyList<(long MemberId, string? Note)> items,
            long actingMemberId,
            string? imgCheckoutUrl = null)
        {
            if (sessionId <= 0)
                throw new ArgumentException("Buổi điểm danh không hợp lệ");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new NotFoundException("Buổi điểm danh này không tồn tại");
            //if (items == null || items.Count == 0)
            //    throw new ArgumentException("Danh sách điểm danh không được rỗng");

            if (items.Any(x => x.MemberId <= 0))
                throw new ArgumentException("Danh sách chứa mã thành viên không hợp lệ");
            var duplicateIds = items
         .GroupBy(x => x.MemberId)
         .Where(g => g.Count() > 1)
         .Select(g => g.Key)
         .ToList();

            if (duplicateIds.Any())
                throw new ArgumentException(
                    "Danh sách chứa thành viên bị trùng mã với nhau");

           
            var allAttendances = await UnitOfWork.AttendanceRepository.GetAllAsync(
              predicate: a => a.SessionId == sessionId);
            var sessionMemberIds = allAttendances
                .Select(a => a.MemberId)
                .Distinct()
                .ToList();
            var requestedMemberIds = items.Where(x => x.MemberId > 0).Select(x => x.MemberId).Distinct().ToHashSet();

            var existingMemberIds = (await UnitOfWork.MemberRepository.GetAllAsync(
    m => requestedMemberIds.Contains(m.MemberId)))
    .Select(m => m.MemberId)
    .ToHashSet();

            var notExistMembers = requestedMemberIds
                .Where(id => !existingMemberIds.Contains(id))
                .ToList();

            if (notExistMembers.Any())
                throw new NotFoundException("Có thành viên không tồn tại trong hệ thống");

            if (items.Any(x => x.Note != null && string.IsNullOrWhiteSpace(x.Note)))
                throw new ArgumentException("Ghi chú không hợp lệ");
            if (items.Any(x => x.Note != null && x.Note.Length > 255))
                throw new ArgumentException("Ghi chú không được vượt quá 255 ký tự");

            var notInSession = requestedMemberIds.Where(id => !sessionMemberIds.Contains(id)).ToList();
            if (notInSession.Any())
                throw new NotFoundException("Có thành viên không có trong danh sách điểm danh của buổi này.");

            var isResponsible = await UnitOfWork.AttendanceRepository.CountAsync(a =>
                a.SessionId == sessionId && a.AttendanceByMemberId == actingMemberId) > 0;
            if (!isResponsible)
                throw new UnauthorizedAccessException("Bạn không có quyền điểm danh cho buổi này");

            var now = VietnamTimeHelper.Now();
            var checkedOut = new List<AttendanceBM>();
            var notCheckedInMemberIds = new List<long>();

            // Lấy những attendance thuộc phạm vi bạn phụ trách
            var attendancesUnderActing = allAttendances
                .Where(a => a.AttendanceByMemberId == actingMemberId)
                .ToList();

            // Đồng bộ checkout: ai không còn trong request nhưng đã checkout → reset
            foreach (var att in attendancesUnderActing)
            {
                if (!requestedMemberIds.Contains(att.MemberId) && att.CheckoutAt.HasValue)
                {
                    att.CheckoutAt = null;
                    UnitOfWork.AttendanceRepository.Update(att);
                }
            }

            foreach (var (memberId, note) in items)
            {
                if (memberId <= 0) continue;

                var attendance = allAttendances
                    .FirstOrDefault(a => a.MemberId == memberId);

                if (attendance == null)
                    continue;
                if (!attendance.AttendanceByMemberId.HasValue ||
                    attendance.AttendanceByMemberId.Value != actingMemberId)
                    continue;
                if (!attendance.CheckinAt.HasValue)
                {
                    notCheckedInMemberIds.Add(memberId);
                    continue;
                }
                if (attendance.CheckoutAt.HasValue)
                {
                    if (!string.IsNullOrWhiteSpace(note))
                    {
                        attendance.Note = note;
                        UnitOfWork.AttendanceRepository.Update(attendance);
                    }

                    continue;
                }

                attendance.CheckoutAt = now;
                if (!string.IsNullOrWhiteSpace(note))
                    attendance.Note = note;
                if (!string.IsNullOrWhiteSpace(imgCheckoutUrl))
                    attendance.Imgcheckout = imgCheckoutUrl;
                UnitOfWork.AttendanceRepository.Update(attendance);
                checkedOut.Add(_mapper.Map<AttendanceBM>(attendance));
            }
            if (checkedOut.Count > 0)
            {
                var actingMember = await UnitOfWork.MemberRepository.GetByIdAsync(actingMemberId);

                var memberIds = checkedOut.Select(x => x.MemberId);

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    actingMember.UserId,
                    (short)AuditEntityType.Attendance,
                    "CHECK_OUT",
                    $"{actingMember?.FullName ?? "Unknown"} đã check-out {checkedOut.Count} thành viên (MemberId: {string.Join(", ", memberIds)}) tại buổi {session.SessionNo} - {session.Request?.RequestCode}",
                    sessionId
                );
            }
            await UnitOfWork.SaveChangesAsync();
            return (checkedOut, notCheckedInMemberIds);
        }
    }
}
