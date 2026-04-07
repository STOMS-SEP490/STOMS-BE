using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ITransactionService : ICrudService<TransactionBM>
    {
        Task<PagedResult<TransactionBM>> GetPagedFilteredByTransactionDateRangeAsync(
            TransactionBM filter,
            DateTime? startAt,
            DateTime? endAt,
            int pageNumber,
            int pageSize);

        Task<TransactionDetailBM?> GetDetailAsync(long id);
    }
}
