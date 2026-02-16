using STOMS.Service.Services.Common;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces;

public interface ICrudService<TBusinessModel>
{
    Task<TBusinessModel> GetByIdAsync(int id, bool includeDetails = true);
    Task<TBusinessModel> GetByIdAsync(long id, bool includeDetails = true);
    Task<PagedResult<TBusinessModel>> GetPagedAsync(int pageNumber, int pageSize);

    Task<TBusinessModel> CreateAsync(TBusinessModel model);

    Task<TBusinessModel> UpdateAsync(int id, TBusinessModel model);

    Task<TBusinessModel> UpdateAsync(long id, TBusinessModel model);

    Task<bool> DeleteAsync(int id);
    Task<bool> DeleteAsync(long id);

    Task<PagedResult<TBusinessModel>>GetPagedFilteredAsync(TBusinessModel filter,int pageNumber,int pageSize);

}


