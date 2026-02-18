using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class CategoryService : CrudService<Category, CategoryBM>, ICategoryService
    {
        private readonly IMapper _mapper;

        public CategoryService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Category> GetRepository()
            => UnitOfWork.CategoryRepository;

        public override async Task<CategoryBM> CreateAsync(CategoryBM model)
        {
            // 1. Validate Required + Trim
            if (string.IsNullOrWhiteSpace(model.CategoryName))
                throw new ArgumentException("CategoryName là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Description là bắt buộc");

            model.CategoryName = model.CategoryName.Trim();
            model.Description = model.Description.Trim();

            // 2. Validate Length ≤ 255 
            if (model.CategoryName.Length > 255)
                throw new ArgumentException("CategoryName tối đa 255 ký tự");

            if (model.Description.Length > 255)
                throw new ArgumentException("Description tối đa 255 ký tự");

            // Validate Duplicate (ignore case + trim)
            var exists = await UnitOfWork.DbContext.Categories
                .AnyAsync(c => c.CategoryName.ToLower() == model.CategoryName.ToLower());

            if (exists)
                throw new ArgumentException("CategoryName đã tồn tại");

            // Transaction
            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                var created = await base.CreateAsync(model);

                if (created == null)
                    return null;

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return await GetByIdAsync(created.CategoryId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public override async Task<CategoryBM> UpdateAsync(long id, CategoryBM model)
        {
            // Check tồn tại 
            var existing = await UnitOfWork.DbContext.Categories
                .FirstOrDefaultAsync(c => c.CategoryId == id);

            if (existing == null)
                return default;

            // Validate Required + Trim 
            if (string.IsNullOrWhiteSpace(model.CategoryName))
                throw new ArgumentException("CategoryName là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Description là bắt buộc");

            model.CategoryName = model.CategoryName.Trim();
            model.Description = model.Description.Trim();

            // Validate Length ≤ 255 
            if (model.CategoryName.Length > 255)
                throw new ArgumentException("CategoryName tối đa 255 ký tự");

            if (model.Description.Length > 255)
                throw new ArgumentException("Description tối đa 255 ký tự");

            // Validate Duplicate (trừ chính nó)
            var duplicate = await UnitOfWork.DbContext.Categories
                .AnyAsync(c =>
                    c.CategoryId != id &&
                    c.CategoryName.ToLower() == model.CategoryName.ToLower());

            if (duplicate)
                throw new ArgumentException("CategoryName đã tồn tại");

            // Transaction 
            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                existing.CategoryName = model.CategoryName;
                existing.Description = model.Description;

                UnitOfWork.CategoryRepository.Update(existing);

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(id);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

    }
}
