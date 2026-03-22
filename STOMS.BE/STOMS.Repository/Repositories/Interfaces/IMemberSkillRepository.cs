using STOMS.Repository.Models;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces;

public interface IMemberSkillRepository : IGenericRepository<MemberSkill>
{
    Task<MemberSkill?> GetByCompositeKeyAsync(long memberId, long skillId, bool trackChanges = false);
    Task<int> DeactivateAllBySkillIdAsync(long skillId);
    Task<int> CountBySkillIdAsync(long skillId);
}
