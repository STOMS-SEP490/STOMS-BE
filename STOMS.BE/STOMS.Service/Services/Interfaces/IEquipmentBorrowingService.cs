using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IEquipmentBorrowingService : ICrudService<EquipmentBorrowingBM>
    {
        Task<BorrowingBM> UpdateEquipmentBorrowingsAsync(long borrowingId, EquipmentBorrowingUpdateBM request,long userId);
        Task<IReadOnlyList<EquipmentBorrowingBM>> CreateAsync(long borrowingId, IReadOnlyList<long> equipmentIds, long userId);
    }
}
