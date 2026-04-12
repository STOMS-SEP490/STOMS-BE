using STOMS.Repository.Models;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ITeamTopicRepository : IEntityRepository<TeamTopic>
    {
        Task<TeamTopic?> GetByCompositeKeyAsync(long teamId, long topicId, bool trackChanges = false);

        Task<TeamTopic?> GetInactiveByCompositeKeyAsync(long teamId, long topicId, bool trackChanges = false);

        Task<List<TeamTopic>> GetManyAsync(long teamId, IEnumerable<long> topicIds, bool trackChanges = true);

        /// <summary>Deactivate all TeamTopic rows for the given topic. Returns number of rows updated.</summary>
        Task<int> DeactivateAllByTopicIdAsync(long topicId);

        Task<bool> ExistsByTopicIdAsync(long topicId);
    }
}
