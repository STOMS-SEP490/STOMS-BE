using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ITransactionRepository : IEntityRepository<Transaction>
    {
        Task<(IReadOnlyList<Transaction> Items, int Total)> GetPagedWithDetailsByTransactionDateRangeAsync(
            Transaction? filter,
            DateTime? startAt,
            DateTime? endAt,
            int pageNumber,
            int pageSize);

        Task<List<Transaction>> GetTransactionsForExportAsync(DateTime? startAt, DateTime? endAt);
        Task<List<Wallet>> GetAllWalletsWithStatsAsync();
    }
}
