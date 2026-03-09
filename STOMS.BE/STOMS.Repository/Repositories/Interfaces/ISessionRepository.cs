using STOMS.Repository.Models;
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
        Task<List<Session>> GetByIdsAsync(List<long> ids);
        Task<List<Session>> GetByReservationIdAsync(long reservationId);
    }
}
