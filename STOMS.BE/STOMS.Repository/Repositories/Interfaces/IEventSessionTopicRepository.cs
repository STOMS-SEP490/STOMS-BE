using STOMS.Repository.Models;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IEventSessionTopicRepository : IEntityRepository<EventSessionTopic>
    {
        Task<EventSessionTopic?> GetByCompositeKeyAsync(long eventSessionId, long topicId, bool trackChanges = false);
    }
}
