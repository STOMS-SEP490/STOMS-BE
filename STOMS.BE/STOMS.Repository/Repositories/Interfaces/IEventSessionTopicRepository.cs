using STOMS.Repository.Models;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IEventSessionTopicRepository : IEntityRepository<EventSessionTopic>
    {
        Task<EventSessionTopic?> GetByCompositeKeyAsync(long eventSessionId, long topicId, bool trackChanges = false);

        /// <summary>Deactivate all EventSessionTopic rows for the given topic. Returns number of rows updated.</summary>
        Task<int> DeactivateAllByTopicIdAsync(long topicId);

        Task<bool> ExistsByTopicIdAsync(long topicId);
    }
}
