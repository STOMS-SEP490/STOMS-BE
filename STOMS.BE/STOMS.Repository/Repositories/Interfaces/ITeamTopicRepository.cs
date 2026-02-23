using STOMS.Repository.Models;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ITeamTopicRepository : IEntityRepository<TeamTopic>
    {
        Task<TeamTopic?> GetByCompositeKeyAsync(long teamId, long topicId, bool trackChanges = false);
    }
}
