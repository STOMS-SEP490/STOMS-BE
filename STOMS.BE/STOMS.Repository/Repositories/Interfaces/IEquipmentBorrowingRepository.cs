using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IEquipmentBorrowingRepository : IEntityRepository<EquipmentBorrowing>
    {
        Task<bool> IsEquipmentBorrowedAsync(long equipmentId);

        Task<List<EquipmentBorrowing>> GetBorrowingConflictsAsync(
     List<long> equipmentIds,
     DateTime startAt,
     DateTime endAt);

        Task<IReadOnlyList<EquipmentBorrowing>> GetByBorrowingIdAsync(long borrowingId);

    }
}
