using STOMS.Repository.Models;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ITeamService : ICrudService<TeamBM>
    {
        Task<TeamBM?> AssignLeaderAsync(long teamId, long leaderMemberId);

        Task AddMembersAsync(long teamId, IReadOnlyList<long> memberIds, long actorMemberId);
        Task RemoveMembersAsync(IReadOnlyList<long> memberIds, long actorMemberId);
        Task<TeamDetailBM> GetTeamByMemberIdAsync(long memberId);

        Task<bool> DeleteAsync(long teamId, long actorMemberId);
        Task<TeamBM> CreateAsync(TeamBM model, long actorMemberId);
        Task<TeamBM?> UpdateAsync(long teamId, TeamBM model, long actorMemberId);
        Task<TeamBM?> GetTeamsByTokenAsync(long id, List<string>? roles);
    }
}
