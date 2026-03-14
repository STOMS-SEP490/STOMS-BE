using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ITeamTopicService : ICrudService<TeamTopicBM>
    {
        Task<TeamTopicBM?> GetByCompositeKeyAsync(long teamId, long topicId);
        Task<bool> DeleteByCompositeKeyAsync(long teamId, long topicId);
        Task<TeamTopicBM?> ReactivateByCompositeKeyAsync(long teamId, long topicId);
        Task<IReadOnlyList<TeamTopicBM>> CreateManyForTeamAsync(long teamId, IEnumerable<long> topicIds);
        Task<int> RemoveTopicsFromTeamAsync(long teamId, IEnumerable<long> topicIds);
        Task ActivateManyAsync(long teamId, IEnumerable<long> topicIds);
        Task DeactivateManyAsync(long teamId, IEnumerable<long> topicIds);
    }
}
