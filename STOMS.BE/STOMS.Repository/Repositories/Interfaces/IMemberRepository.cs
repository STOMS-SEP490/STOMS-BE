using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IMemberRepository : IEntityRepository<Member>
    {
        Task<Member?> GetByUserIdAsync(long userId);
        Task<Member?> GetByEmailAsync(string email, bool trackChanges = false);
        Task<bool> ExistsByIdAsync(long memberId);
        Task<Member?> GetByIdAsync(long memberId);
        Task<IReadOnlyList<Member>> GetTeamMembersWithSkillsAsync(long teamId, long roleId);
        Task<IReadOnlyList<Member>> GetMembersWithSkillsByRoleAsync(long roleId);

        Task<(List<Session> Sessions, int TotalItems)> GetMemberTeachingScheduleAsync(
                 long memberId,
                 DateTime? fromDate,
                 DateTime? toDate,
                 string? keyword,
                 List<short>? statuses,
                 int pageNumber,
                 int pageSize);

        Task<bool> IsPhoneDuplicateAsync(long memberId, string phone);
        Task<bool> IsCinDuplicateAsync(long memberId, string cin);

        Task<bool> HasMembersAsync(long teamId);

        Task<int> CountByTeamIdAsync(long teamId);

        Task<int> CountActiveUsersByTeamIdAsync(long teamId);

        Task<List<Member>> GetMembersByRoleAsync(long roleId);
        Task<List<(long MemberId, long UserId)>> GetActiveUserIdsByMemberIdsAsync(List<long> memberIds);
    }
}
