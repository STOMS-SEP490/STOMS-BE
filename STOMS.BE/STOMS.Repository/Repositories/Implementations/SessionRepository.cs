using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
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

                // ===== Status đơn (legacy — vẫn giữ để không break CrudService base) =====
                if (filter.Status > 0)
                {
                    query = query.Where(x =>
                        x.Status == filter.Status);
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

        /// <summary>
        /// Paged filter với hỗ trợ Statuses (multi), TeamId, MemberId.
        /// </summary>
        public async Task<(IReadOnlyList<Session> Items, int Total)>
            GetPagedFilteredWithExtrasAsync(
                SessionExtrasFilter filter,
                int pageNumber,
                int pageSize)
        {
            var query = _dbContext.Sessions
                .AsNoTracking()
                // Assignments → StaffMember → User (cần cho AssignmentResponse.StaffMember)
                .Include(x => x.Assignments)
                    .ThenInclude(a => a.StaffMember)
                        .ThenInclude(m => m.User)
                // Attendances
                .Include(x => x.Attendances)
                // Request
                .Include(x => x.Request)
                // Contracts
                .Include(x => x.Contracts)
                // TaskReports
                .Include(x => x.TaskReports)
                // TeamSessions
                .Include(x => x.TeamSessions)
                // EventSessions
                .Include(x => x.EventSession)
                    // EventSessionsSkill
                    .ThenInclude(x => x.EventSessionSkills)
                        // Skill
                        .ThenInclude(x => x.Skill)
                //SubjectSkill
                .Include(x => x.SubjectSession)
                    // subjectSkill
                    .ThenInclude(x => x.Subject)
                        // Skill
                        .ThenInclude(x => x.SubjectSkills)
                           .ThenInclude(x => x.Skill)
                .AsQueryable();

            // ===== SessionId =====
            if (filter.SessionId > 0)
                query = query.Where(x => x.SessionId == filter.SessionId);

            // ===== RequestId =====
            if (filter.RequestId > 0)
                query = query.Where(x => x.RequestId == filter.RequestId);

            // ===== SessionNo =====
            if (filter.SessionNo > 0)
                query = query.Where(x => x.SessionNo == filter.SessionNo);

            // ===== Statuses (multi-value) =====
            if (filter.Statuses != null && filter.Statuses.Count > 0)
            {
                var statusValues = filter.Statuses.ToList();
                query = query.Where(x => statusValues.Contains(x.Status));
            }

            // ===== SubjectSessionId =====
            if (filter.SubjectSessionId.HasValue && filter.SubjectSessionId > 0)
                query = query.Where(x => x.SubjectSessionId == filter.SubjectSessionId);

            // ===== EventSessionId =====
            if (filter.EventSessionId.HasValue && filter.EventSessionId > 0)
                query = query.Where(x => x.EventSessionId == filter.EventSessionId);

            // ===== BorrowingId =====
            if (filter.BorrowingId.HasValue && filter.BorrowingId > 0)
                query = query.Where(x => x.BorrowingId == filter.BorrowingId);

            // ===== ReservationId =====
            if (filter.ReservationId.HasValue && filter.ReservationId > 0)
                query = query.Where(x => x.ReservationId == filter.ReservationId);

            // ===== Location =====
            if (!string.IsNullOrWhiteSpace(filter.Location))
                query = query.Where(x => x.Location.ToLower().Contains(filter.Location.ToLower()));

            // ===== IsOnline =====
            if (filter.IsOnline.HasValue)
                query = query.Where(x => x.IsOnline == filter.IsOnline);

            // ===== TeamId (via TeamSessions) =====
            if (filter.TeamId.HasValue && filter.TeamId > 0)
                query = query.Where(x => x.TeamSessions.Any(ts => ts.TeamId == filter.TeamId.Value));

            // ===== MemberId (via Assignments) =====
            if (filter.MemberId.HasValue && filter.MemberId > 0)
                query = query.Where(x => x.Assignments.Any(a =>
                    a.StaffMemberId == filter.MemberId.Value &&
                    a.Status != 3 && // REJECTED
                    a.Status != 4)); // CANCELLED

            // ===== ProgramCoordinatorId (via Request) =====
            if (filter.ProgramCoordinatorId.HasValue && filter.ProgramCoordinatorId > 0)
                query = query.Where(x =>
                    x.Request != null &&
                    x.Request.ProgramCoordinatorId.HasValue &&
                    x.Request.ProgramCoordinatorId.Value == filter.ProgramCoordinatorId.Value);

            // ===== HasContract (theo member trong token) =====
            if (filter.HasContract.HasValue && filter.ContractMemberId.HasValue && filter.ContractMemberId > 0)
            {
                if (filter.HasContract.Value)
                {
                    query = query.Where(x => x.Contracts.Any(c => c.CreatedByMemberId == filter.ContractMemberId.Value));
                }
                else
                {
                    query = query.Where(x => !x.Contracts.Any(c => c.CreatedByMemberId == filter.ContractMemberId.Value));
                }
            }

            if (filter.StartAt.HasValue)
            {
                query = query.Where(x => x.EndAt > filter.StartAt.Value);
            }

            if (filter.EndAt.HasValue)
            {
                query = query.Where(x => x.StartAt < filter.EndAt.Value);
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
                // Assignments → StaffMember → User (email, role)
                .Include(s => s.Assignments)
                    .ThenInclude(a => a.StaffMember)
                        .ThenInclude(m => m.User)
                // Assignments → StaffMember → MemberSkills → Skill
                .Include(s => s.Assignments)
                    .ThenInclude(a => a.StaffMember)
                        .ThenInclude(m => m.MemberSkills)
                            .ThenInclude(ms => ms.Skill)
                // Attendances
                .Include(s => s.Attendances)
                // Contracts → CreatedByMember → User
                .Include(s => s.Contracts)
                    .ThenInclude(c => c.CreatedByMember)
                        .ThenInclude(m => m.User)
                // TaskReports
                .Include(s => s.TaskReports)
                // TeamSessions → Team (cho TeamSessionResponse.Team)
                .Include(s => s.TeamSessions)
                    .ThenInclude(ts => ts.Team)
                // Request trực tiếp (cho ContractResponse.Request — tránh cycle Contracts→Session→Request)
                .Include(s => s.Request)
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
                .Include(s => s.SubjectSession)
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
                .Include(s => s.Assignments
                    .Where(a => a.Status == 1
                             || a.Status == 2 ))
                .Include(s => s.Reservation)
                    .ThenInclude(r => r.EquipmentReservations)
                .Include(s => s.Request)
                    .ThenInclude(r => r.Sessions)
                .ToListAsync();
        }
        public async Task<List<Session>> GetSessionsForAutoProcessAsync(Expression<Func<Session, bool>> predicate)
        {
            return await _dbContext.Sessions
                .Include(x => x.Request)
                .Include(x => x.Assignments.Where(a => a.Status == 2))
                .Include(x => x.Reservation)
                    .ThenInclude(r => r.EquipmentReservations)
                .Where(predicate)
                .ToListAsync();
        }

        public async Task<List<Session>> GetAssignedSessionsToStartAsync(DateTime now)
        {
            return await _dbContext.Sessions
                .Where(s =>
                    s.Status == 6 &&
                    s.StartAt <= now &&
                    s.Request.Status == 5
                )
                .Include(x => x.Request)
                .Include(x => x.Assignments.Where(a => a.Status == 2))
                .Include(x => x.Attendances)
                .ToListAsync(); // KHÔNG AsNoTracking
        }


        public async Task<Session?> GetByIdWithFullDetailsAsync(long id)
        {
            return await _dbContext.Sessions
                .AsNoTracking()
                // Assignments → StaffMember → User (cần cho AssignmentResponse.StaffMember)
                .Include(x => x.Assignments)
                    .ThenInclude(a => a.StaffMember)
                        .ThenInclude(m => m.User)
                // Attendances
                .Include(x => x.Attendances)
                // Request
                .Include(x => x.Request)
                // Contracts
                .Include(x => x.Contracts)
                .ThenInclude(a => a.CreatedByMember)
                        .ThenInclude(m => m.User)
                // TaskReports
                .Include(x => x.TaskReports)
                    .ThenInclude(a => a.Expenses)
                .Include(x => x.TaskReports)
                   .ThenInclude(a => a.Member)
                        .ThenInclude(m => m.User)
                // TeamSessions
                .Include(x => x.TeamSessions)
                   .ThenInclude(a => a.Team)
                // EventSessions
                .Include(x => x.EventSession)
                    // EventSessionsSkill
                    .ThenInclude(x => x.EventSessionSkills)
                        // Skill
                        .ThenInclude(x => x.Skill)
                // EventSessions
                .Include(x => x.EventSession)
                    // EventSessionsSkill
                    .ThenInclude(x => x.EventSessionTopics)
                        // Skill
                        .ThenInclude(x => x.Topic)
                //SubjectSkill
                .Include(x => x.SubjectSession)
                    // subjectSkill
                    .ThenInclude(x => x.Subject)
                        // Skill
                        .ThenInclude(x => x.SubjectSkills)
                           .ThenInclude(x => x.Skill)
                .Include(x => x.SubjectSession)
                    .ThenInclude(ss => ss.Subject)
                        .ThenInclude(s => s.Topic)
                .FirstOrDefaultAsync(s => s.SessionId == id);
        }
        public async Task<List<Session>> GetOngoingSessionsToCompleteAsync(DateTime now)
        {
            return await _dbContext.Sessions
                .Where(s =>
                    s.Status == 8 &&
                    s.EndAt <= now
                )
                .Include(x => x.Request)
                .Include(x => x.Assignments.Where(a => a.Status == 2)) 
                .Include(x => x.Attendances)
                .ToListAsync(); // KHÔNG AsNoTracking
        }
        public async Task<IReadOnlyList<Session>> GetSessionsWithDetailsForTodayAsync(DateTime today)
        {
            var tomorrow = today.AddDays(1);

            return await _dbContext.Sessions
                .AsNoTracking()
                .Include(s => s.Request)            // include Request
                .Include(x => x.Assignments.Where(a => a.Status == 2))        // include Assignments approved
                .Where(s => s.StartAt >= today && s.StartAt < tomorrow && s.Status == 6  && s.Request.Status == 5) // include sesssion assigned and request published
                .ToListAsync();
        }

        public async Task<bool> AreAllSessionsAssigningOrCancelledAsync(long requestId)
        {
            var statuses = await _dbContext.Sessions
      .Where(s => s.RequestId == requestId)
      .Select(s => s.Status)
      .ToListAsync();

            if (!statuses.Any())
                return false;

            var anyAssigning = statuses.Any(s => s == 4);

            var anyApproved = statuses.Any(s => s == 2);

            //  Rule của bạn
            return anyAssigning && !anyApproved;
        }

        public async Task<List<Session>> GetSessionsForExportAsync(DateTime? startAt, DateTime? endAt)
        {
            var query = _dbContext.Sessions
                .AsNoTracking()
                .Include(x => x.Request)
                .Include(x => x.SubjectSession)
                .ThenInclude(x => x.Subject)
                .ThenInclude(x => x.Topic)
                .Include(x => x.EventSession)
                .ThenInclude(x => x.EventSessionTopics)
                 .ThenInclude(x => x.Topic)
                 .Include(x => x.TeamSessions)
                .OrderBy(x => x.Request!.RequestCode)
                    .ThenBy(x => x.SessionNo)
                .AsQueryable();

            if (startAt.HasValue)
                query = query.Where(x => x.StartAt >= startAt.Value);

            if (endAt.HasValue)
            {
                var endExclusive = endAt.Value.AddDays(1); // 👈 rất quan trọng
                query = query.Where(x => x.StartAt < endExclusive);
            }

            return await query.ToListAsync();
        }

        public async Task<IReadOnlyList<Session>> GetApprovedConflictingSessionsAsync(
            long excludeSessionId,
            DateTime sessionStart,
            DateTime sessionEnd)
        {
            return await _dbContext.Sessions
                .AsNoTracking()
                .Include(s => s.EventSession)
                    .ThenInclude(es => es.EventSessionTopics)
                .Include(s => s.SubjectSession)
                    .ThenInclude(ss => ss.Subject)
                        .ThenInclude(subj => subj.Topic)
                .Include(s => s.TeamSessions)
                    .ThenInclude(ts => ts.Team)
                        .ThenInclude(t => t.TeamTopics)
                .Where(s =>
                    s.SessionId != excludeSessionId &&
                    s.Status == 2 &&
                    s.StartAt < sessionEnd &&
                    s.EndAt > sessionStart)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Session>> GetConflictingSessionsByStatusAsync(
            long excludeSessionId,
            DateTime sessionStart,
            DateTime sessionEnd,
            short[] statuses)
        {
            return await _dbContext.Sessions
                .AsNoTracking()
                .Include(s => s.EventSession)
                    .ThenInclude(es => es.EventSessionTopics)
                .Include(s => s.SubjectSession)
                    .ThenInclude(ss => ss.Subject)
                        .ThenInclude(subj => subj.Topic)
                .Include(s => s.TeamSessions)
                    .ThenInclude(ts => ts.Team)
                        .ThenInclude(t => t.TeamTopics)
                .Where(s =>
                    s.SessionId != excludeSessionId &&
                    statuses.Contains(s.Status) &&
                    s.StartAt < sessionEnd &&
                    s.EndAt > sessionStart)
                .ToListAsync();
        }
    }
}
