using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ITeamSessionRepository : IEntityRepository<TeamSession>
    {
        Task<TeamSession?> GetByKeyAsync(long teamId, long sessionId, bool includeDetails = true);

        Task<IReadOnlyList<TeamSession>> GetBySessionAsync(long sessionId);

        Task<int> CountBySessionAsync(long sessionId);
    }
}
