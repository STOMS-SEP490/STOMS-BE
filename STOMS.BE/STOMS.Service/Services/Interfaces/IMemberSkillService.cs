using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces;

public interface IMemberSkillService
{
    Task<PagedResult<MemberSkillBM>> GetPagedFilteredAsync(MemberSkillBM filter, int pageNumber, int pageSize);
    Task<MemberSkillBM?> GetByCompositeKeyAsync(long memberId, long skillId);
    Task<MemberSkillBM> CreateAsync(MemberSkillBM model);
    Task<IReadOnlyList<MemberSkillBM>> AssignSkillsForMemberAsync(long memberId, IEnumerable<long> skillIds, long actorMemberId);
    Task<bool> DeleteAsync(long memberId, long skillId);
    Task<MemberSkillBM> ActivateAsync(long memberId, long skillId);
    Task<MemberSkillBM> DeactivateAsync(long memberId, long skillId);
    Task ActivateManyAsync(long memberId, IEnumerable<long> skillIds, long actorMemberId);
    Task DeactivateManyAsync(long memberId, IEnumerable<long> skillIds, long actorMemberId);
}
