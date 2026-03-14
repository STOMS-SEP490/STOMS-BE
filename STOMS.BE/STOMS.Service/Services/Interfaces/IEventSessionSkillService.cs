using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IEventSessionSkillService : ICrudService<EventSessionSkillBM>
    {
        Task<EventSessionSkillBM?> GetByCompositeKeyAsync(long eventSessionId, long skillId);
        Task<bool> DeleteByCompositeKeyAsync(long eventSessionId, long skillId);
        Task<EventSessionSkillBM?> ReactivateByCompositeKeyAsync(long eventSessionId, long skillId);
        Task AssignManyAsync(long eventSessionId, IEnumerable<long> skillIds);
        Task ActivateManyAsync(long eventSessionId, IEnumerable<long> skillIds);
        Task DeactivateManyAsync(long eventSessionId, IEnumerable<long> skillIds);
    }
}
