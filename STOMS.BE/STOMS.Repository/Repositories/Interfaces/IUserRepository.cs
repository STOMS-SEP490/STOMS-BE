using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IUserRepository : IEntityRepository<User>
    {
        Task<(IReadOnlyList<User> Items, int Total)> GetPagedWithDetailsAsync(User? filter, int pageNumber, int pageSize, bool? isActiveFilter);

        /// <summary>
        /// Lấy user theo email (nên truyền vào email đã chuẩn hoá: trim + toLower).
        /// </summary>
        Task<User?> GetByEmailAsync(string email);

        Task<bool> IsEmailExistsAsync(string email, long? excludeUserId = null);
    }
}
