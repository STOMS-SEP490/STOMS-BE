using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Implementations
{
    public class AttendanceRepository : EntityRepository<Attendance>, IAttendanceRepository
    {
        private readonly STOMSContext _dbContext;

        public AttendanceRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<Attendance> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Attendances
                .AsNoTracking()
                .Include(x => x.Session)
                .Include(x => x.Member)
                    .ThenInclude(m => m.User)
                .FirstOrDefaultAsync(x => x.AttendanceId == id);
        }

        public override async Task<Attendance> GetByIdWithDetailsAsync(int id)
        {
            return await GetByIdWithDetailsAsync((long)id);
        }

        public override async Task<(IReadOnlyList<Attendance> Items, int Total)>
            GetPagedWithDetailsAsync(
                Attendance? filter,
                int pageNumber,
                int pageSize)
            => await GetPagedWithDetailsAsync(filter, pageNumber, pageSize, null);

        public async Task<(IReadOnlyList<Attendance> Items, int Total)>
            GetPagedWithDetailsAsync(
                Attendance? filter,
                int pageNumber,
                int pageSize,
                long? assignmentStaffTeamId)
        {
            var query = _dbContext.Attendances
                .AsNoTracking()
                .Include(x => x.Session)
                .Include(x => x.Member)
                    .ThenInclude(m => m.User)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo AttendanceId
                if (filter.AttendanceId > 0)
                    query = query.Where(x => x.AttendanceId == filter.AttendanceId);

                // Filter theo MemberId
                if (filter.MemberId > 0)
                    query = query.Where(x => x.MemberId == filter.MemberId);

                // Filter theo SessionId
                if (filter.SessionId > 0)
                    query = query.Where(x => x.SessionId == filter.SessionId);

                // Filter theo AttendanceByMemberId
                if (filter.AttendanceByMemberId.HasValue &&
                    filter.AttendanceByMemberId > 0)
                {
                    query = query.Where(x =>
                        x.AttendanceByMemberId ==
                        filter.AttendanceByMemberId);
                }

                // Filter CheckinAt (theo ngày)
                if (filter.CheckinAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CheckinAt.HasValue &&
                        x.CheckinAt.Value.Date ==
                        filter.CheckinAt.Value.Date);
                }

                // Filter CheckoutAt (theo ngày)
                if (filter.CheckoutAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CheckoutAt.HasValue &&
                        x.CheckoutAt.Value.Date ==
                        filter.CheckoutAt.Value.Date);
                }

                // Filter Note (Contains + ignore case)
                if (!string.IsNullOrWhiteSpace(filter.Note))
                {
                    query = query.Where(x =>
                        x.Note.ToLower()
                        .Contains(filter.Note.ToLower()));
                }
            }

            // Assignment: StaffMemberId = attendance.MemberId, StaffMember.TeamId = filter team
            if (assignmentStaffTeamId.HasValue && assignmentStaffTeamId.Value > 0)
            {
                var tid = assignmentStaffTeamId.Value;
                query = query.Where(a =>
                    _dbContext.Assignments.Any(asg =>
                        asg.SessionId == a.SessionId &&
                        asg.StaffMemberId == a.MemberId &&
                        asg.StaffMemberId != null &&
                        asg.StaffMember != null &&
                        asg.StaffMember.TeamId == tid));
            }

            // Tổng record
            var total = await query.CountAsync();

            // Paging
            var items = await query
                .OrderByDescending(x => x.AttendanceId)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }
        public async Task<bool> HasCompletedAttendanceAsync(long sessionId, long memberId)
        {
            return await _dbContext.Attendances.AnyAsync(x =>
                x.SessionId == sessionId &&
                x.MemberId == memberId &&
                x.CheckinAt != null &&
                x.CheckoutAt != null);
        }

        public async Task DeleteByMemberAndSessionAsync(long memberId, long sessionId)
        {
            var items = await _dbContext.Attendances
                .Where(a => a.MemberId == memberId && a.SessionId == sessionId)
                .ToListAsync();

            if (items.Count == 0)
                return;

            _dbContext.Attendances.RemoveRange(items);
        }

        public async Task<bool> HasAttendanceInCompletedSessionAsync(long memberId, long requestId)
        {
            if (memberId <= 0 || requestId <= 0)
                return false;

            return await _dbContext.Attendances
                .AsNoTracking()
                .AnyAsync(a =>
                    a.MemberId == memberId &&
                    a.Session != null &&
                    a.Session.RequestId == requestId &&
                    a.Session.Status == 9 &&
                    a.CheckoutAt != null);
        }

        public async Task<List<Attendance>> GetBySessionIdAsync(long sessionId)
        {
            return await _dbContext.Attendances
                .Where(a => a.SessionId == sessionId)
                .ToListAsync();
        }
        public void DeleteRange(IEnumerable<Attendance> attendances)
        {
            _dbContext.Attendances.RemoveRange(attendances);
        }

        public async Task<List<Attendance>> GetAttendancesBySessionAndTeamAsync(long sessionId, long teamId)
        {
            return await _dbContext.Attendances
                .Where(a => a.SessionId == sessionId && a.Member.TeamId == teamId)
                .ToListAsync();
        }

        public Task<bool> HasAttendanceForMemberInSessionAsync(long sessionId, long memberId)
        {
            if (sessionId <= 0 || memberId <= 0)
                return Task.FromResult(false);

            return _dbContext.Attendances.AnyAsync(a =>
                a.SessionId == sessionId && a.MemberId == memberId);
        }

        public async Task<List<Attendance>> GetAttendancesForExportAsync(DateTime? startAt, DateTime? endAt)
        {
            var query = _dbContext.Attendances
                .AsNoTracking()
                .Include(x => x.Member)
                    .ThenInclude(m => m.User)

                .Include(x => x.AttendanceByMember)
                    .ThenInclude(m => m.User)

                .Include(x => x.Session)
                    .ThenInclude(s => s.Request)

                .Include(x => x.Session)
                    .ThenInclude(s => s.SubjectSession)
                    .ThenInclude(ss => ss.Subject)
                    .ThenInclude(su => su.Topic)

                .Include(x => x.Session)
                    .ThenInclude(s => s.EventSession)
                    .ThenInclude(es => es.EventSessionTopics)
                    .ThenInclude(est => est.Topic)
                .Include(x => x.Session)
                     .ThenInclude(s => s.Assignments)
                .OrderBy(x => x.Session!.Request!.RequestCode)
                    .ThenBy(x => x.Session!.SessionNo)
                    .ThenBy(x => x.CheckinAt)
                .AsQueryable();

            if (startAt.HasValue)
                query = query.Where(x => x.CheckinAt >= startAt.Value);

            if (endAt.HasValue)
                query = query.Where(x => x.CheckinAt < endAt.Value.AddDays(1));

            return await query.ToListAsync();
        }

        public async Task<List<Attendance>> GetCandidatesForFaceRecognitionAsync(long sessionId, long attendanceByMemberId)
        {
            return await _dbContext.Attendances
                .AsNoTracking()
                .Include(a => a.Member)
                .Where(a =>
                    a.SessionId == sessionId &&
                    a.AttendanceByMemberId == attendanceByMemberId)
                .ToListAsync();
        }
    }
}