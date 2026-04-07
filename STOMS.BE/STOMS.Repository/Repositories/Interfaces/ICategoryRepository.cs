using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ICategoryRepository : IEntityRepository<Category>
    {
        Task<bool> IsCategoryNameExistsAsync(string categoryName);
        Task<Category?> GetByIdAsync(int id);

        Task<bool> IsCategoryNameDuplicateAsync(long id, string categoryName);
        Task<bool> ExistsAsync(long categoryId);
    }
}
