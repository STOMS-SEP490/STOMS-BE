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
    public class SessionRepository : EntityRepository<Session>, ISessionRepository
    {
        private readonly STOMSContext _dbContext;

        public SessionRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<Session> Items, int Total)>
GetPagedWithDetailsAsync(
    Session? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.Sessions
                .AsNoTracking()

                // ===== Include navigation =====


                .Include(x => x.Assignments)
                .Include(x => x.Attendances)
                .Include(x => x.Contracts)
                .Include(x => x.TaskReports)
                .Include(x => x.TeamSessions)

                .AsQueryable();

            if (filter != null)
            {
                // ===== SessionId =====
                if (filter.SessionId > 0)
                {
                    query = query.Where(x =>
                        x.SessionId == filter.SessionId);
                }

                // ===== Request =====
                if (filter.RequestId > 0)
                {
                    query = query.Where(x =>
                        x.RequestId == filter.RequestId);
                }

                // ===== SessionNo =====
                if (filter.SessionNo > 0)
                {
                    query = query.Where(x =>
                        x.SessionNo == filter.SessionNo);
                }

                // ===== Status (SMALLINT enum) =====
                if (filter.Status > 0)
                {
                    query = query.Where(x =>
                        x.Status == filter.Status);
                }

                // ===== Notes =====
                if (!string.IsNullOrWhiteSpace(
                        filter.Notes))
                {
                    query = query.Where(x =>
                        x.Notes.ToLower() ==
                        filter.Notes.ToLower());
                }

                // ===== SubjectSession =====
                if (filter.SubjectSessionId.HasValue &&
                    filter.SubjectSessionId > 0)
                {
                    query = query.Where(x =>
                        x.SubjectSessionId ==
                        filter.SubjectSessionId);
                }

                // ===== EventSession =====
                if (filter.EventSessionId.HasValue &&
                    filter.EventSessionId > 0)
                {
                    query = query.Where(x =>
                        x.EventSessionId ==
                        filter.EventSessionId);
                }

                // ===== Borrowing =====
                if (filter.BorrowingId.HasValue &&
                    filter.BorrowingId > 0)
                {
                    query = query.Where(x =>
                        x.BorrowingId ==
                        filter.BorrowingId);
                }

                // ===== Reservation =====
                if (filter.ReservationId.HasValue &&
                    filter.ReservationId > 0)
                {
                    query = query.Where(x =>
                        x.ReservationId ==
                        filter.ReservationId);
                }

                // ===== TeachersRequired =====
                if (filter.TeachersRequired.HasValue &&
                    filter.TeachersRequired > 0)
                {
                    query = query.Where(x =>
                        x.TeachersRequired ==
                        filter.TeachersRequired);
                }

                // ===== TasRequired =====
                if (filter.TasRequired.HasValue &&
                    filter.TasRequired > 0)
                {
                    query = query.Where(x =>
                        x.TasRequired ==
                        filter.TasRequired);
                }

                // ===== Location =====
                if (!string.IsNullOrWhiteSpace(
                        filter.Location))
                {
                    query = query.Where(x =>
                        x.Location.ToLower()
                            .Contains(
                                filter.Location.ToLower()));
                }

                // ===== IsOnline =====
                if (filter.IsOnline.HasValue)
                {
                    query = query.Where(x =>
                        x.IsOnline ==
                        filter.IsOnline);
                }

                // ===== StartAt =====
                if (filter.StartAt != default)
                {
                    query = query.Where(x =>
                        x.StartAt.Date ==
                        filter.StartAt.Date);
                }

                // ===== EndAt =====
                if (filter.EndAt != default)
                {
                    query = query.Where(x =>
                        x.EndAt.Date ==
                        filter.EndAt.Date);
                }

                // ===== CreatedAt =====
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }

                // ===== UpdatedAt =====
                if (filter.UpdatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.UpdatedAt.HasValue &&
                        x.UpdatedAt.Value.Date ==
                        filter.UpdatedAt.Value.Date);
                }
            }

            // ===== Total =====
            var total = await query.CountAsync();

            // ===== Paging =====
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public override async Task<Session> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Sessions
                .Include(x => x.Assignments)
                .Include(x => x.Attendances)
                .Include(x => x.Contracts)
                .Include(x => x.TaskReports)
                .Include(x => x.TeamSessions)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.SessionId == id);
        }

        public async Task<Session?> GetByIdWithDetailsForAssignmentStaffAsync(long id)
        {
            return await _dbContext.Sessions
                .AsNoTracking()
                .Include(s => s.Assignments)
                    .ThenInclude(a => a.StaffMember)
                        .ThenInclude(m => m.User)
                .Include(s => s.Assignments)
                    .ThenInclude(a => a.StaffMember)
                        .ThenInclude(m => m.MemberSkills)
                            .ThenInclude(ms => ms.Skill)
                .Include(s => s.Attendances)
                .Include(s => s.Contracts)
                .Include(s => s.TaskReports)
                .Include(s => s.TeamSessions)
                .FirstOrDefaultAsync(s => s.SessionId == id);
        }

        public async Task<Session?> GetByIdAsync(long sessionId)
        {
            return await _dbContext.Sessions
                .Include(s => s.Request)
                .FirstOrDefaultAsync(x => x.SessionId == sessionId);
        }

        public async Task<Session?> GetByIdWithTopicAndSkillDataAsync(long sessionId)
        {
            return await _dbContext.Sessions
                .AsNoTracking()
                .Include(s => s.EventSession)
                    .ThenInclude(es => es.EventSessionSkills)
                .Include(s => s.EventSession)
                    .ThenInclude(es => es.EventSessionTopics)
                .Include(s => s.SubjectSession)
                    .ThenInclude(ss => ss.Subject)
                        .ThenInclude(sub => sub.SubjectSkills)
                .FirstOrDefaultAsync(s => s.SessionId == sessionId);
        }
        public async Task<List<Session>> GetByIdsAsync(List<long> ids)
        {
            return await _dbContext.Sessions
                .Include(x => x.Request)
                .Where(x => ids.Contains(x.SessionId))
                .ToListAsync();
        }
        public async Task<List<Session>> GetByReservationIdAsync(long reservationId)
        {
            return await _dbContext.Sessions
                .Where(x => x.ReservationId == reservationId)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Session>> GetOverlappingSessionsForSuggestedTeamsAsync(
            long currentSessionId,
            DateTime startAt,
            DateTime endAt,
            IReadOnlyList<long> teamIds)
        {
            if (teamIds == null || teamIds.Count == 0)
                return Array.Empty<Session>();

            return await _dbContext.Sessions
                .AsNoTracking()
                .Where(s =>
                    s.SessionId != currentSessionId &&
                    s.StartAt < endAt &&
                    s.EndAt > startAt &&
                    s.TeamSessions.Any(ts => teamIds.Contains(ts.TeamId)))
                .Include(s => s.TeamSessions.Where(ts => teamIds.Contains(ts.TeamId)))
                .Include(s => s.Assignments)
                    .ThenInclude(a => a.StaffMember)
                        .ThenInclude(m => m.User)
                            .ThenInclude(u => u.Role)
                .ToListAsync();
        }

        public async Task<List<Session>> GetSessionsForMemberWithContractFilterAsync(
    long memberId,
    bool? hasContract)
        {

            var query = _dbContext.Sessions
                .AsNoTracking()
                .Include(s=>s.SubjectSession)
                .Include(s => s.EventSession)
                .Include(s => s.Assignments)
                .Include(s => s.Attendances)
                .Include(s => s.Contracts)
                    .ThenInclude(c => c.CreatedByMember)
                        .ThenInclude(m => m.User)
                .Include(s => s.Request)
                .AsQueryable();


            query = query.Where(s =>
                s.Status == 9 &&
                s.Assignments.Any(a =>
                    a.StaffMemberId == memberId &&
                    a.Status == 2) &&
                s.Attendances.Any(att =>
                    att.MemberId == memberId &&
                    att.CheckinAt != null &&
                    att.CheckoutAt != null));

            if (hasContract.HasValue)
            {
                if (hasContract.Value)
                {
                    query = query.Where(s =>
                        s.Contracts.Any(c => c.CreatedByMemberId == memberId));
                }
                else
                {
                    query = query.Where(s =>
                        !s.Contracts.Any(c => c.CreatedByMemberId == memberId));
                }
            }

            return await query
                .OrderByDescending(s => s.StartAt)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Session>> GetByTeamIdAsync(long teamId)
        {
            return await _dbContext.Sessions
                .AsNoTracking()
                .Include(s => s.TeamSessions)
                .Where(s => s.TeamSessions.Any(ts => ts.TeamId == teamId))
                .ToListAsync();
        }

        public async Task<(IReadOnlyList<Session> Items, int Total)> GetPublishedAsync(
            int pageNumber,
            int pageSize)
        {
            const short requestPublished = 5; // RequestStatus.Published

            var query = _dbContext.Sessions
                .AsNoTracking()
                .Include(s => s.TeamSessions)
                .Include(s => s.Request)
                .Where(s => s.Request != null && s.Request.Status == requestPublished);

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(s => s.StartAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<(IReadOnlyList<Session> Items, int Total)> GetPublishedByTeamAsync(
            long teamId,
            int pageNumber,
            int pageSize)
        {
            const short requestPublished = 5; // RequestStatus.Published

            var query = _dbContext.Sessions
                .AsNoTracking()
                .Include(s => s.TeamSessions)
                .Include(s => s.Request)
                .Where(s =>
                    s.Request != null &&
                    s.Request.Status == requestPublished &&
                    s.TeamSessions.Any(ts => ts.TeamId == teamId));

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(s => s.StartAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<IReadOnlyList<Session>> GetByRequestAndTeamAsync(long requestId, long teamId)
        {
            return await _dbContext.Sessions
                .AsNoTracking()
                .Include(s => s.TeamSessions)
                .Where(s =>
                    s.RequestId == requestId &&
                    s.TeamSessions.Any(ts => ts.TeamId == teamId))
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Session>> GetByRequestAndMemberAsync(long requestId, long memberId)
        {
            return await _dbContext.Sessions
                .AsNoTracking()
                .Include(s => s.Assignments)
                .Where(s =>
                    s.RequestId == requestId &&
                    s.Assignments.Any(a => a.StaffMemberId == memberId))
                .ToListAsync();
        }

        public async Task<bool> AreAllSessionsAssigningForRequestAsync(long requestId, short assigningStatus)
        {
            // Nếu request không có session nào, coi như không "all assigning"
            var statuses = await _dbContext.Sessions
                .AsNoTracking()
                .Where(s => s.RequestId == requestId)
                .Select(s => s.Status)
                .ToListAsync();

            if (statuses.Count == 0)
                return false;

            return statuses.All(status => status == assigningStatus);
        }

        public async Task<List<Session>> GetSessionsForCancelAsync(List<long> sessionIds)
        {
            return await _dbContext.Sessions
                .Where(s => sessionIds.Contains(s.SessionId))
                .Include(s => s.Assignments)
                .Include(s => s.Reservation)
                    .ThenInclude(r => r.EquipmentReservations)
                .Include(s => s.Request)
                    .ThenInclude(r => r.Sessions)
                .ToListAsync();
        }

    }
}
