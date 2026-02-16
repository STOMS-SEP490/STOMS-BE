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
    public class RoleRepository : EntityRepository<Role>, IRoleRepository
    {
        private readonly STOMSContext _dbContext;

        public RoleRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }
        public override async Task<(IReadOnlyList<Role> Items, int Total)>
GetPagedWithDetailsAsync(
    Role? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.Roles
                .AsNoTracking()
                .Include(x => x.Users)
                .AsQueryable();

            if (filter != null)
            {
                // ===== RoleId =====
                if (filter.RoleId > 0)
                {
                    query = query.Where(x =>
                        x.RoleId == filter.RoleId);
                }

                // ===== RoleName =====
                if (!string.IsNullOrWhiteSpace(
                        filter.RoleName))
                {
                    query = query.Where(x =>
                        x.RoleName.ToLower()
                            .Contains(
                                filter.RoleName.ToLower()));
                }
            }

            // ===== Total =====
            var total = await query.CountAsync();

            // ===== Paging =====
            var items = await query
                .OrderByDescending(x => x.RoleId)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

    }
}
