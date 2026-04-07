using System.Collections.Generic;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces;

public interface IEntityRepository<TEntity> : IGenericRepository<TEntity> where TEntity : class
{
    Task<TEntity> GetByIdWithDetailsAsync(int id);
    Task<TEntity> GetByIdWithDetailsAsync(long id);
    Task<(IReadOnlyList<TEntity> Items, int Total)> GetPagedWithDetailsAsync(int pageNumber, int pageSize);
}


