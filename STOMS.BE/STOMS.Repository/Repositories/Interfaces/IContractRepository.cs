using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IContractRepository : IEntityRepository<Contract>
    {
        Task<bool> IsContractCodeExistsAsync(string contractCode);
        Task<bool> ExistsByMemberAndSessionAsync(long sessionId, long memberId);

        Task<bool> IsContractCodeDuplicateAsync(long id, string contractCode);
    }
}
