using STOMS.Repository.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ITeamRepository : IEntityRepository<Team>
    {
        /// <summary>
        /// Gets teams with members and their skills. If topicIds is not null/empty, only teams that have at least one matching topic are returned.
        /// </summary>
        Task<IReadOnlyList<Team>> GetTeamsWithMembersAndSkillsAsync(IReadOnlyList<long>? topicIds);

        Task<Team?> GetTeamDetailAsync(long teamId);
        Task<Team?> GetByLeaderMemberIdAsync(long leaderMemberId);

        Task<bool> IsTeamNameExistsAsync(string teamName, long? excludeId = null);
    }
}
