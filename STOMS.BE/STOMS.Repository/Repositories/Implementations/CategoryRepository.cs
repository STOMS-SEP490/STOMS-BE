using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Implementations
{
    public class CategoryRepository : EntityRepository<Category>, ICategoryRepository
    {
        private readonly STOMSContext _dbContext;

        public CategoryRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }
        public override async Task<(IReadOnlyList<Category> Items, int Total)>
    GetPagedWithDetailsAsync(
        Category? filter,
        int pageNumber,
        int pageSize)
        {
            var query = _dbContext.Categories
                .AsNoTracking()
                //.Include(x => x.Equipment)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo CategoryId
                //if (filter.CategoryId > 0)
                //{
                //    query = query.Where(x =>
                //        x.CategoryId == filter.CategoryId);
                //}

                // Filter theo CategoryName
                if (!string.IsNullOrWhiteSpace(filter.CategoryName))
                {
                    query = query.Where(x =>
                        x.CategoryName.ToLower()
                        .Contains(filter.CategoryName.ToLower()));
                }

                // Filter theo Description
                if (!string.IsNullOrWhiteSpace(filter.Description))
                {
                    query = query.Where(x =>
                        x.Description.ToLower()
                        .Contains(filter.Description.ToLower()));
                }

                // Filter theo CreatedAt
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }
            }

            // Tổng record
            var total = await query.CountAsync();

            // Paging + sort newest
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public override async Task<Category> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Categories
                .Include(x => x.Equipment)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.CategoryId == id);
        }
        public async Task<bool> IsCategoryNameExistsAsync(string categoryName)
        {
            return await _dbContext.Categories.AnyAsync(c =>
                c.CategoryName.ToLower().Trim() == categoryName.ToLower().Trim());
        }
        public async Task<Category?> GetByIdAsync(int id)
        {
            return await _dbContext.Categories.FirstOrDefaultAsync(c => c.CategoryId == id);
        }

        public async Task<bool> IsCategoryNameDuplicateAsync(long id, string categoryName)
        {
            categoryName = categoryName.Trim().ToLower();

            return await _dbContext.Categories.AnyAsync(c =>
                c.CategoryId != id &&
                c.CategoryName.ToLower().Trim() == categoryName);
        }
        public async Task<bool> ExistsAsync(long categoryId)
        {
            return await _dbContext.Categories.AnyAsync(x => x.CategoryId == categoryId);
        }
    }
}
