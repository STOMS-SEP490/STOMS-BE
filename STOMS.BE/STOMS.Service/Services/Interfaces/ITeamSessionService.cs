using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ITeamSessionService : ICrudService<TeamSessionBM>
    {
        Task<TeamSessionBM> GetByKeyAsync(long teamId, long sessionId, bool includeDetails = true);
        Task<TeamSessionBM> UpdateAsync(long teamId, long sessionId, TeamSessionBM model);
        Task<bool> DeleteAsync(long teamId, long sessionId);
        Task<IReadOnlyList<TeamSessionBM>> BulkCreateAsync(long sessionId, IReadOnlyList<TeamSessionBM> items);
        Task<IReadOnlyList<TeamSessionBM>> ReplaceForSessionAsync(long sessionId, IReadOnlyList<TeamSessionBM> items);
    }
}
