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
    public class AssignmentRepository : EntityRepository<Assignment>, IAssignmentRepository
    {
        private readonly STOMSContext _dbContext;

        private const short StatusRejected = 3;
        private const short StatusCancelled = 4;

        public AssignmentRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<Assignment> Items, int Total)> GetPagedWithDetailsAsync(
                Assignment? filter,
                int pageNumber,
                int pageSize)
        {
            var query = _dbContext.Assignments
                .AsNoTracking()
                .Include(x => x.Session)
                .Include(x => x.StaffMember)
                    .ThenInclude(m => m.User)
                .AsQueryable();

            if (filter != null)
            {
                if (filter.AssignmentId > 0)
                    query = query.Where(x => x.AssignmentId == filter.AssignmentId);

                if (filter.SessionId > 0)
                    query = query.Where(x => x.SessionId == filter.SessionId);

                if (filter.StaffMemberId > 0)
                    query = query.Where(x => x.StaffMemberId == filter.StaffMemberId);

                if (!string.IsNullOrWhiteSpace(filter.StaffRole))
                    query = query.Where(x => x.StaffRole.ToLower()
                        .Contains(filter.StaffRole.ToLower()));

                // Status (SMALLINT enum)
                if (filter.Status > 0)
                    query = query.Where(x => x.Status == filter.Status);

                // AssignedByMemberId
                if (filter.AssignedByMemberId > 0)
                    query = query.Where(x => x.AssignedByMemberId == filter.AssignedByMemberId);

                if (filter.AssignedAt.HasValue)
                    query = query.Where(x => x.AssignedAt.Value.Date
                        == filter.AssignedAt.Value.Date);

                if (!string.IsNullOrWhiteSpace(filter.Reason))
                    query = query.Where(x => x.Reason.ToLower()
                        .Contains(filter.Reason.ToLower()));

                if (filter.ApprovedAt.HasValue)
                    query = query.Where(x => x.ApprovedAt.Value.Date
                        == filter.ApprovedAt.Value.Date);

                // ApprovedByMemberId
                if (filter.ApprovedByMemberId > 0)
                    query = query.Where(x => x.ApprovedByMemberId == filter.ApprovedByMemberId);
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.AssignmentId)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<(IReadOnlyList<Assignment> Items, int Total)> GetPagedWithDetailsByTeamAsync(
            Assignment? filter,
            int pageNumber,
            int pageSize,
            long? teamId)
        {
            var query = _dbContext.Assignments
                .AsNoTracking()
                .Include(x => x.Session)
                .Include(x => x.StaffMember)
                    .ThenInclude(m => m.User)
                .AsQueryable();

            if (filter != null)
            {
                if (filter.AssignmentId > 0)
                    query = query.Where(x => x.AssignmentId == filter.AssignmentId);

                if (filter.SessionId > 0)
                    query = query.Where(x => x.SessionId == filter.SessionId);

                if (filter.StaffMemberId > 0)
                    query = query.Where(x => x.StaffMemberId == filter.StaffMemberId);

                if (!string.IsNullOrWhiteSpace(filter.StaffRole))
                    query = query.Where(x => x.StaffRole.ToLower()
                        .Contains(filter.StaffRole.ToLower()));

                if (filter.Status > 0)
                    query = query.Where(x => x.Status == filter.Status);

                if (filter.AssignedByMemberId > 0)
                    query = query.Where(x => x.AssignedByMemberId == filter.AssignedByMemberId);

                if (filter.AssignedAt.HasValue)
                    query = query.Where(x => x.AssignedAt.Value.Date
                        == filter.AssignedAt.Value.Date);

                if (!string.IsNullOrWhiteSpace(filter.Reason))
                    query = query.Where(x => x.Reason.ToLower()
                        .Contains(filter.Reason.ToLower()));

                if (filter.ApprovedAt.HasValue)
                    query = query.Where(x => x.ApprovedAt.Value.Date
                        == filter.ApprovedAt.Value.Date);

                if (filter.ApprovedByMemberId > 0)
                    query = query.Where(x => x.ApprovedByMemberId == filter.ApprovedByMemberId);
            }

            if (teamId is > 0)
            {
                query = query.Where(x =>
                    (x.StaffMember != null && x.StaffMember.TeamId == teamId) ||
                    (x.AssignedByMember != null && x.AssignedByMember.TeamId == teamId));
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.AssignmentId)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public override async Task<Assignment> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Assignments
                .Include(a => a.Session)
                .ThenInclude(a => a.Request)
                .Include(a => a.StaffMember)
                    .ThenInclude(m => m.User)
                .FirstOrDefaultAsync(a => a.AssignmentId == id);
        }
        public async Task<bool> IsStaffAssignedToSessionAsync(long sessionId, long staffMemberId)
        {
            return await _dbContext.Assignments.AnyAsync(x =>
                x.SessionId == sessionId &&
                x.StaffMemberId == staffMemberId &&
                x.Status == 2);
        }

        public async Task<IReadOnlyList<Assignment>> GetBySessionIdAsync(long sessionId)
        {
            return await _dbContext.Assignments
                .Include(a => a.Session)
                .ThenInclude(a => a.Request)
                .Where(x => x.SessionId == sessionId)
                .ToListAsync();
        }

        public async Task<Assignment?> GetByIdForStaffSuggestionAsync(long assignmentId)
        {
            return await _dbContext.Assignments
                .AsNoTracking()
                .Include(a => a.AssignedByMember)
                    .ThenInclude(m => m.User)
                        .ThenInclude(u => u.Role)
                .Include(a => a.Session)
                    .ThenInclude(s => s.EventSession)
                        .ThenInclude(es => es.EventSessionSkills)
                .Include(a => a.Session)
                    .ThenInclude(s => s.SubjectSession)
                        .ThenInclude(ss => ss.Subject)
                            .ThenInclude(sub => sub.SubjectSkills)
                .FirstOrDefaultAsync(a => a.AssignmentId == assignmentId);
        }

        public async Task<IReadOnlyList<Assignment>> GetAssignmentsForMembersWithinWindowAsync(
            IReadOnlyList<long> memberIds,
            DateTime windowStart,
            DateTime windowEnd,
            long currentSessionId)
        {
            if (memberIds == null || memberIds.Count == 0)
                return Array.Empty<Assignment>();

            return await _dbContext.Assignments
                .AsNoTracking()
                .Where(a =>
                    a.StaffMemberId.HasValue &&
                    memberIds.Contains(a.StaffMemberId.Value) &&
                    a.SessionId != currentSessionId &&
                    a.Status != StatusRejected &&
                    a.Status != StatusCancelled &&
                    a.Session.StartAt >= windowStart &&
                    a.Session.StartAt <= windowEnd)
                .Include(a => a.Session)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Assignment>> GetAssignmentsForMembersInSessionByStatusAsync(
            long sessionId,
            IReadOnlyList<long> memberIds,
            short status)
        {
            if (sessionId <= 0 || memberIds == null || memberIds.Count == 0)
                return Array.Empty<Assignment>();

            return await _dbContext.Assignments
                .AsNoTracking()
                .Where(a =>
                    a.SessionId == sessionId &&
                    a.StaffMemberId.HasValue &&
                    memberIds.Contains(a.StaffMemberId.Value) &&
                    a.Status == status)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Assignment>> GetAssignmentsForMembersInSessionAsync(
            long sessionId,
            IReadOnlyList<long> memberIds)
        {
            if (sessionId <= 0 || memberIds == null || memberIds.Count == 0)
                return Array.Empty<Assignment>();

            return await _dbContext.Assignments
                .AsNoTracking()
                .Where(a =>
                    a.SessionId == sessionId &&
                    a.StaffMemberId.HasValue &&
                    memberIds.Contains(a.StaffMemberId.Value))
                .ToListAsync();
        }

        public async Task<Assignment?> GetFirstTimeConflictAsync(
            long staffMemberId,
            long currentSessionId,
            DateTime? currentStartAt,
            DateTime? currentEndAt)
        {
            if (!currentStartAt.HasValue || !currentEndAt.HasValue)
                return null;

            var start = currentStartAt.Value;
            var end = currentEndAt.Value;

            return await _dbContext.Assignments
                .AsNoTracking()
                .Include(a => a.Session)
                .Where(a =>
                    a.StaffMemberId.HasValue &&
                    a.StaffMemberId.Value == staffMemberId &&
                    a.SessionId != currentSessionId &&
                    a.Status != StatusRejected &&
                    a.Status != StatusCancelled &&
                    a.Session != null &&
                    a.Session.StartAt < end &&
                    a.Session.EndAt > start)
                .OrderBy(a => a.AssignmentId)
                .FirstOrDefaultAsync();
        }


        public async Task<bool> ExistsBySessionAssignedByAndStatusesAsync(
            long sessionId,
            long assignedByMemberId,
            IReadOnlyList<short> statuses)
        {
            if (statuses == null || statuses.Count == 0)
                return false;

            return await _dbContext.Assignments
                .AsNoTracking()
                .AnyAsync(a =>
                    a.SessionId == sessionId &&
                    a.AssignedByMemberId == assignedByMemberId &&
                    statuses.Contains(a.Status));
        }

        public async Task ReassignAssignedByMemberForTeamAsync(
            long teamId,
            long oldAssignedByMemberId,
            long? newAssignedByMemberId,
            IReadOnlyList<short> statuses)
        {
            if (statuses == null || statuses.Count == 0)
                return;

            // Lấy danh sách SessionId thuộc team thông qua TeamSession
            var sessionIds = await _dbContext.TeamSessions
                .Where(ts => ts.TeamId == teamId)
                .Select(ts => ts.SessionId)
                .ToListAsync();

            if (sessionIds.Count == 0)
                return;

            var assignments = await _dbContext.Assignments
                .Where(a =>
                    sessionIds.Contains(a.SessionId) &&
                    a.AssignedByMemberId == oldAssignedByMemberId &&
                    statuses.Contains(a.Status))
                .ToListAsync();

            if (assignments.Count == 0)
                return;

            foreach (var a in assignments)
                a.AssignedByMemberId = newAssignedByMemberId;
        }

        public async Task<IReadOnlyList<long>> GetStaffMemberIdsBySessionAndRoleAsync(long sessionId, string staffRole)
        {
            return await _dbContext.Assignments
                .AsNoTracking()
                .Where(a =>
                    a.SessionId == sessionId &&
                    a.StaffMemberId.HasValue &&
                    a.StaffRole.ToLower() == staffRole.ToLower())
                .Select(a => a.StaffMemberId!.Value)
                .Distinct()
                .ToListAsync();
        }

        public async Task<List<Assignment>> GetAssignmentsForExportAsync(DateTime? startAt, DateTime? endAt)
        {
            var query = _dbContext.Assignments
                .AsNoTracking()
                .Include(x => x.StaffMember)
                                .ThenInclude(x => x.User)
                .Include(x => x.AssignedByMember)
                .Include(x => x.ApprovedByMember)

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
                    .ThenInclude(s => s.TeamSessions)
                    .ThenInclude(ts => ts.Team)

                .OrderBy(x => x.Session!.Request!.RequestCode)
                    .ThenBy(x => x.Session!.SessionNo)
                    .ThenBy(x => x.AssignedAt)
                .AsQueryable();

            if (startAt.HasValue)
                query = query.Where(x => x.AssignedAt >= startAt.Value);

            if (endAt.HasValue)
                query = query.Where(x => x.AssignedAt < endAt.Value.AddDays(1));

            return await query.ToListAsync();
        }
    }
}
