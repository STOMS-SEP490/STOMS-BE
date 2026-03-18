using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IBorrowingService : ICrudService<BorrowingBM>
    {
        Task<BorrowingBM> UpdateStatusAsync(long id, string status);
        Task<BorrowingBM> CreateAsync(BorrowingBM model, long userId);
    }
}
