using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IEquipmentRepository : IEntityRepository<Equipment>
    {
        Task<List<long>> GetExistingEquipmentIdsAsync(List<long> equipmentIds);
        Task<List<Equipment>> GetBorrowedEquipmentsAsync(List<long> equipmentIds);

        Task<List<Equipment>> GetInvalidEquipmentAsync(List<long> equipmentIds);
        Task<List<Equipment>> GetByIdsAsync(List<long> equipmentIds);
        Task<bool> ExistsByCodeAsync(string equipmentCode);
        Task<bool> IsCodeDuplicateAsync(long equipmentId, string equipmentCode);
        IQueryable<Equipment> GetQuery();

        Task<List<Equipment>> GetInvalidEquipmentsAsync(List<long> equipmentIds);

        Task<bool> IsCategoryInUseAsync(long categoryId);
    }
}
