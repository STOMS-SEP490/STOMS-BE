using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IContractService : ICrudService<ContractBM>
    {
        Task<PagedResult<ContractBM>> GetPagedFilteredByCreatedAtRangeAsync(
            ContractBM filter,
            DateTime? startAt,
            DateTime? endAt,
            int pageNumber,
            int pageSize);

        Task<ContractBM> MarkAsPaidAsync(long id);
    }
}
