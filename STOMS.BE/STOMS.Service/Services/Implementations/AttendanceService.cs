using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;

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

            var db = UnitOfWork.DbContext;

            var session = await db.Sessions
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SessionId == sessionId);

            if (session == null)
                throw new ArgumentException("Session không tồn tại");

            var now = VietnamTimeHelper.Now();
            if (now >= session.StartAt)
                throw new ArgumentException("Chỉ được uỷ quyền trước khi session bắt đầu");

            var hasActingAsCurrent = await db.Attendances.AnyAsync(a =>
                a.SessionId == sessionId &&
                a.AttendanceByMemberId == actingMemberId);

            if (!hasActingAsCurrent)
                throw new ArgumentException("Bạn không phải là người đang điểm danh cho session này");

            var delegateAttendanceExists = await db.Attendances.AnyAsync(a =>
                a.SessionId == sessionId &&
                a.MemberId == delegateToMemberId);

            if (!delegateAttendanceExists)
                throw new ArgumentException("Người được uỷ quyền không có mặt trong session này");

            var attendancesToUpdate = await db.Attendances
                .Where(a => a.SessionId == sessionId && a.AttendanceByMemberId == actingMemberId)
                .ToListAsync();

            if (!attendancesToUpdate.Any())
                throw new ArgumentException("Không tìm thấy bản ghi điểm danh để uỷ quyền");

            foreach (var att in attendancesToUpdate)
            {
                att.AttendanceByMemberId = delegateToMemberId;
            }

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

            var db = UnitOfWork.DbContext;

            var session = await db.Sessions.AsNoTracking().FirstOrDefaultAsync(s => s.SessionId == sessionId);
            if (session == null)
                throw new ArgumentException("Session không tồn tại");

            var isResponsible = await db.Attendances.AnyAsync(a =>
                a.SessionId == sessionId && a.AttendanceByMemberId == actingMemberId);
            if (!isResponsible)
                throw new ArgumentException("Bạn không phải là người có trách nhiệm điểm danh session này");

            var requestedMemberIds = items.Where(x => x.MemberId > 0).Select(x => x.MemberId).Distinct().ToHashSet();

            // Member trong session do mình phụ trách nhưng không nằm trong request → coi như trốn về, set CheckinAt = null
            var attendancesUnderActing = await db.Attendances
                .Where(a => a.SessionId == sessionId && a.AttendanceByMemberId == actingMemberId)
                .ToListAsync();
            foreach (var att in attendancesUnderActing)
            {
                if (!requestedMemberIds.Contains(att.MemberId) && att.CheckinAt.HasValue)
                {
                    att.CheckinAt = null;
                }
            }

            if (items.Count == 0)
            {
                await UnitOfWork.SaveChangesAsync();
                return (new List<AttendanceBM>(), new List<long>());
            }

            var sessionMemberIds = await db.Attendances
                .Where(a => a.SessionId == sessionId)
                .Select(a => a.MemberId)
                .Distinct()
                .ToListAsync();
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

                var attendance = await db.Attendances
                    .FirstOrDefaultAsync(a => a.SessionId == sessionId && a.MemberId == memberId);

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
                checkedIn.Add(_mapper.Map<AttendanceBM>(attendance));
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

            var db = UnitOfWork.DbContext;

            var session = await db.Sessions.AsNoTracking().FirstOrDefaultAsync(s => s.SessionId == sessionId);
            if (session == null)
                throw new ArgumentException("Session không tồn tại");

            var isResponsible = await db.Attendances.AnyAsync(a =>
                a.SessionId == sessionId && a.AttendanceByMemberId == actingMemberId);
            if (!isResponsible)
                throw new ArgumentException("Bạn không phải là người có trách nhiệm điểm danh session này");

            var requestedMemberIds = items.Where(x => x.MemberId > 0).Select(x => x.MemberId).Distinct().ToList();
            var sessionMemberIds = await db.Attendances
                .Where(a => a.SessionId == sessionId)
                .Select(a => a.MemberId)
                .Distinct()
                .ToListAsync();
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

                var attendance = await db.Attendances
                    .FirstOrDefaultAsync(a => a.SessionId == sessionId && a.MemberId == memberId);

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
                checkedOut.Add(_mapper.Map<AttendanceBM>(attendance));
            }

            await UnitOfWork.SaveChangesAsync();
            return (checkedOut, notCheckedInMemberIds);
        }
    }
}
