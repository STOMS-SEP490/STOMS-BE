using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System.Linq;

namespace STOMS.Service.Services.Implementations
{
    public class AttendanceService : CrudService<Attendance, AttendanceBM>, IAttendanceService
    {
        private readonly IMapper _mapper;

        public AttendanceService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Attendance> GetRepository()
            => UnitOfWork.AttendanceRepository;

        public async Task DelegateAttendanceAsync(long sessionId, long delegateToMemberId, long actingMemberId)
        {
            if (sessionId <= 0)
                throw new ArgumentException("SessionId không hợp lệ");
            if (delegateToMemberId <= 0)
                throw new ArgumentException("Member được uỷ quyền không hợp lệ");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);

            if (session == null)
                throw new ArgumentException("Session không tồn tại");

            var now = VietnamTimeHelper.Now();
            if (now >= session.StartAt)
                throw new ArgumentException("Chỉ được uỷ quyền trước khi session bắt đầu");

            var hasActingAsCurrent = await UnitOfWork.AttendanceRepository.CountAsync(a =>
                a.SessionId == sessionId &&
                a.AttendanceByMemberId == actingMemberId) > 0;

            if (!hasActingAsCurrent)
                throw new ArgumentException("Bạn không phải là người đang điểm danh cho session này");

            var delegateAttendanceExists = await UnitOfWork.AttendanceRepository.CountAsync(a =>
                a.SessionId == sessionId &&
                a.MemberId == delegateToMemberId) > 0;

            if (!delegateAttendanceExists)
                throw new ArgumentException("Người được uỷ quyền không có mặt trong session này");

            var attendancesToUpdate = await UnitOfWork.AttendanceRepository.GetAllAsync(
                predicate: a => a.SessionId == sessionId && a.AttendanceByMemberId == actingMemberId);

            if (!attendancesToUpdate.Any())
                throw new ArgumentException("Không tìm thấy bản ghi điểm danh để uỷ quyền");

            foreach (var att in attendancesToUpdate)
            {
                att.AttendanceByMemberId = delegateToMemberId;
                UnitOfWork.AttendanceRepository.Update(att);
            }
            var actingMember = await UnitOfWork.MemberRepository.GetByIdAsync(actingMemberId);
            var delegateMember = await UnitOfWork.MemberRepository.GetByIdAsync(delegateToMemberId);

            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                actingMember.UserId,
                (short)AuditEntityType.Attendance,
                "DELEGATE_ATTENDANCE",
                $"Member {actingMember.FullName} đã uỷ quyền điểm danh cho {delegateMember.FullName} (MemberId: {delegateToMemberId}) tại buổi {session.SessionNo} - {session.Request?.RequestCode}",
                sessionId
            );
            await UnitOfWork.SaveChangesAsync();
        }

        public async Task<(IReadOnlyList<AttendanceBM> CheckedIn, IReadOnlyList<long> SkippedMemberIds)> CheckInBatchAsync(
            long sessionId,
            IReadOnlyList<(long MemberId, string? Note)> items,
            long actingMemberId)
        {
            if (sessionId <= 0)
                throw new ArgumentException("SessionId không hợp lệ");
            if (items == null)
                throw new ArgumentException("Danh sách điểm danh không hợp lệ");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new ArgumentException("Session không tồn tại");

            var isResponsible = await UnitOfWork.AttendanceRepository.CountAsync(a =>
                a.SessionId == sessionId && a.AttendanceByMemberId == actingMemberId) > 0;
            if (!isResponsible)
                throw new ArgumentException("Bạn không phải là người có trách nhiệm điểm danh session này");

            var requestedMemberIds = items.Where(x => x.MemberId > 0).Select(x => x.MemberId).Distinct().ToHashSet();

            // Member trong session do mình phụ trách nhưng không nằm trong request → coi như trốn về, set CheckinAt = null
            var attendancesUnderActing = await UnitOfWork.AttendanceRepository.GetAllAsync(
                predicate: a => a.SessionId == sessionId && a.AttendanceByMemberId == actingMemberId);
            foreach (var att in attendancesUnderActing)
            {
                if (!requestedMemberIds.Contains(att.MemberId) && att.CheckinAt.HasValue)
                {
                    att.CheckinAt = null;
                    UnitOfWork.AttendanceRepository.Update(att);
                }
            }

            if (items.Count == 0)
            {
                await UnitOfWork.SaveChangesAsync();
                return (new List<AttendanceBM>(), new List<long>());
            }

            var allAttendances = await UnitOfWork.AttendanceRepository.GetAllAsync(
                predicate: a => a.SessionId == sessionId);
            var sessionMemberIds = allAttendances
                .Select(a => a.MemberId)
                .Distinct()
                .ToList();
            var notInSession = requestedMemberIds.Where(id => !sessionMemberIds.Contains(id)).ToList();
            if (notInSession.Any())
                throw new ArgumentException(
                    "Các member sau không có trong danh sách điểm danh của session: " + string.Join(", ", notInSession));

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
                    skippedMemberIds.Add(memberId);
                    continue;
                }

                attendance.CheckinAt = now;
                if (!string.IsNullOrWhiteSpace(note))
                    attendance.Note = note;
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
            long actingMemberId)
        {
            if (sessionId <= 0)
                throw new ArgumentException("SessionId không hợp lệ");
            if (items == null || items.Count == 0)
                throw new ArgumentException("Danh sách điểm danh không được rỗng");

            var session = await UnitOfWork.SessionRepository.GetByIdAsync(sessionId);
            if (session == null)
                throw new ArgumentException("Session không tồn tại");

            var isResponsible = await UnitOfWork.AttendanceRepository.CountAsync(a =>
                a.SessionId == sessionId && a.AttendanceByMemberId == actingMemberId) > 0;
            if (!isResponsible)
                throw new ArgumentException("Bạn không phải là người có trách nhiệm điểm danh session này");

            var requestedMemberIds = items.Where(x => x.MemberId > 0).Select(x => x.MemberId).Distinct().ToList();
            var allAttendances = await UnitOfWork.AttendanceRepository.GetAllAsync(
                predicate: a => a.SessionId == sessionId);
            var sessionMemberIds = allAttendances
                .Select(a => a.MemberId)
                .Distinct()
                .ToList();
            var notInSession = requestedMemberIds.Where(id => !sessionMemberIds.Contains(id)).ToList();
            if (notInSession.Any())
                throw new ArgumentException(
                    "Các member sau không có trong danh sách điểm danh của session: " + string.Join(", ", notInSession));

            var now = VietnamTimeHelper.Now();
            var checkedOut = new List<AttendanceBM>();
            var notCheckedInMemberIds = new List<long>();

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
                    continue;

                attendance.CheckoutAt = now;
                if (!string.IsNullOrWhiteSpace(note))
                    attendance.Note = note;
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
