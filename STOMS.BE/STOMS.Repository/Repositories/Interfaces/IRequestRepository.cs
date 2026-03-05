using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IRequestRepository : IEntityRepository<Request>
    {
        Task<Request?> GetForUpdateAsync(long id);

        Task<Request?> GetForApprovalAsync(long id);

        Task<Request?> GetForRejectAsync(long id);

        Task<bool> ExistsCodeAsync(string code);

        Task<int> CountByCodePrefixAsync(string prefix);
    }
}
