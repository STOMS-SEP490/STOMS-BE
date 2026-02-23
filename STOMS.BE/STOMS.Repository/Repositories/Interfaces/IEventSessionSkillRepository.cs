using STOMS.Repository.Models;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IEventSessionSkillRepository : IEntityRepository<EventSessionSkill>
    {
        Task<EventSessionSkill?> GetByCompositeKeyAsync(long eventSessionId, long skillId, bool trackChanges = false);
    }
}
