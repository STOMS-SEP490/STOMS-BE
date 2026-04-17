using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IBorrowingRepository : IEntityRepository<Borrowing>
    {
        Task<Borrowing?> GetBorrowingWithEquipmentsAsync(long borrowingId);
        Task<Borrowing?> GetDetailAsync(long borrowingId);
        Task<Borrowing?> GetFullDetailAsync(long borrowingId);
        Task<(IReadOnlyList<Borrowing> Items, int Total)> GetPagedWithDetailsAsync(
            Borrowing? filter,
            long? equipmentId,
            int pageNumber,
            int pageSize);
    }
}
