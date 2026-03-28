using AutoMapper;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace STOMS.Service.Services.Implementations;

public abstract class CrudService<TEntity, TBusinessModel> : ICrudService<TBusinessModel>
    where TEntity : class
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    protected readonly IUnitOfWork UnitOfWork;

    protected CrudService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;   
        UnitOfWork = unitOfWork;
    }

    protected abstract IEntityRepository<TEntity> GetRepository();

    public virtual async Task<TBusinessModel> GetByIdAsync(int id, bool includeDetails = true)
    {
        var repo = GetRepository();
        var entity = includeDetails
            ? await repo.GetByIdWithDetailsAsync(id)
            : await repo.GetByIdAsync(id);
        return _mapper.Map<TBusinessModel>(entity);
    }
    public virtual async Task<TBusinessModel> GetByIdAsync(long id, bool includeDetails = true)
    {
        var repo = GetRepository();
        var entity = includeDetails
            ? await repo.GetByIdWithDetailsAsync(id)
            : await repo.GetByIdAsync(id);
        return _mapper.Map<TBusinessModel>(entity);
    }

    public async Task<PagedResult<TBusinessModel>> GetPagedAsync(int pageNumber, int pageSize)
    {
        var repo = GetRepository();
        var (entities, total) = await repo.GetPagedWithDetailsAsync(pageNumber, pageSize);
        var items = _mapper.Map<IReadOnlyList<TBusinessModel>>(entities);
        var totalPages = (int)Math.Ceiling((double)total / pageSize);
        return new PagedResult<TBusinessModel>
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalItems = total,
            TotalPages = totalPages,
            Items = items
        };
    }

    public virtual async Task<TBusinessModel> CreateAsync(TBusinessModel model)
    {
        var entity = _mapper.Map<TEntity>(model);
        await GetRepository().AddAsync(entity);
        await _unitOfWork.SaveChangesAsync();
        return _mapper.Map<TBusinessModel>(entity);
    }

    public virtual async Task<TBusinessModel> UpdateAsync(int id, TBusinessModel model)
    {
        var repo = GetRepository();
        // Use tracking = true for update operations
        var existing = await repo.GetByIdAsync(id, trackChanges: true);
        if (existing == null)
        {
            return default;
        }

        _mapper.Map(model, existing);
        repo.Update(existing);
        await _unitOfWork.SaveChangesAsync();
        return _mapper.Map<TBusinessModel>(existing);
    }

    public virtual async Task<TBusinessModel> UpdateAsync(long id, TBusinessModel model)
    {
        var repo = GetRepository();
        // Use tracking = true for update operations
        var existing = await repo.GetByIdAsync(id, trackChanges: true);
        if (existing == null)
        {
            return default;
        }

        _mapper.Map(model, existing);
        repo.Update(existing);
        await _unitOfWork.SaveChangesAsync();
        return _mapper.Map<TBusinessModel>(existing);
    }
    public async Task<bool> DeleteAsync(int id)
    {
        var repo = GetRepository();
        // Use tracking = true for delete operations
        var existing = await repo.GetByIdAsync(id, trackChanges: true);
        if (existing == null)
        {
            return false;
        }
        repo.Delete(existing);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public virtual async Task<bool> DeleteAsync(long id)
    {
        var repo = GetRepository();
        // Use tracking = true for delete operations
        var existing = await repo.GetByIdAsync(id, trackChanges: true);
        if (existing == null)
        {
            return false;
        }
        repo.Delete(existing);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public virtual async Task<PagedResult<TBusinessModel>> GetPagedFilteredAsync(TBusinessModel filter, int pageNumber, int pageSize)
    {
        // Lấy generic repo
        var repo = GetRepository();

        // Map filter
        var repositoryFilter =
            _mapper.Map<TEntity>(filter);

        // Query
        var (entities, total) =
            await repo.GetPagedWithDetailsAsync(
                repositoryFilter,
                pageNumber,
                pageSize);

        // Map lại BM
        var items =
            _mapper.Map<IReadOnlyList<TBusinessModel>>(entities);

        var totalPages =
            (int)Math.Ceiling((double)total / pageSize);

        return new PagedResult<TBusinessModel>
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalItems = total,
            TotalPages = totalPages,
            Items = items
        };
    }


}


