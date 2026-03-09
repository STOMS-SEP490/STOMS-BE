using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ISessionRepository : IEntityRepository<Session>
    {
        Task<Session?> GetByIdAsync(long sessionId);

        /// <summary>
        /// Gets session by id with EventSession (skills, topics) or SubjectSession (subject with skills and topic) for suggest-team logic.
        /// </summary>
        Task<Session?> GetByIdWithTopicAndSkillDataAsync(long sessionId);
<<<<<<< HEAD

        /// <summary>
        /// Gets sessions that overlap with the provided time range and already have one of the candidate teams assigned.
        /// Includes only the team allocations for the candidate teams and all assignments for conflict analysis.
        /// </summary>
        Task<IReadOnlyList<Session>> GetOverlappingSessionsForSuggestedTeamsAsync(
            long currentSessionId,
            DateTime startAt,
            DateTime endAt,
            IReadOnlyList<long> teamIds);
=======
        Task<List<Session>> GetByIdsAsync(List<long> ids);
        Task<List<Session>> GetByReservationIdAsync(long reservationId);
>>>>>>> f5dc8b26469dc2415f5bc6c0d0c4fde3b7c38eb1
    }
}
