using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ICategoryService : ICrudService<CategoryBM>
    {
        Task<CategoryBM> CreateAsync(CategoryBM model, long userId);
        Task<CategoryBM> UpdateAsync(long id, CategoryBM model, long userId);
        Task<bool> DeleteAsync(long id, long userId);
    }
}
