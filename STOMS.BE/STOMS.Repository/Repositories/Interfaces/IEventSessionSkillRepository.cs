using STOMS.Repository.Models;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IEventSessionSkillRepository : IEntityRepository<EventSessionSkill>
    {
        Task<EventSessionSkill?> GetByCompositeKeyAsync(long eventSessionId, long skillId, bool trackChanges = false);

        /// <summary>Deactivate all EventSessionSkill rows for the given skill. Returns number of rows updated.</summary>
        Task<int> DeactivateAllBySkillIdAsync(long skillId);

        Task<int> CountBySkillIdAsync(long skillId);
    }
}
