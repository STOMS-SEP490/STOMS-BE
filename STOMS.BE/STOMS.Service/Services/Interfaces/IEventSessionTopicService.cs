using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IEventSessionTopicService : ICrudService<EventSessionTopicBM>
    {
        Task<EventSessionTopicBM?> GetByCompositeKeyAsync(long eventSessionId, long topicId);
        Task<bool> DeleteByCompositeKeyAsync(long eventSessionId, long topicId);
        Task<EventSessionTopicBM?> ReactivateByCompositeKeyAsync(long eventSessionId, long topicId);
        Task AssignManyAsync(long eventSessionId, IEnumerable<long> topicIds);
        Task ActivateManyAsync(long eventSessionId, IEnumerable<long> topicIds);
        Task DeactivateManyAsync(long eventSessionId, IEnumerable<long> topicIds);
    }
}
