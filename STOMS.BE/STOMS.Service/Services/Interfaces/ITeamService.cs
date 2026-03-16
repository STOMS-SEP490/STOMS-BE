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

        Task AddMembersAsync(long teamId, IReadOnlyList<long> memberIds);

        Task RemoveMembersAsync(IReadOnlyList<long> memberIds);
        Task<TeamDetailBM> GetTeamByMemberIdAsync(long memberId);
    }
}
