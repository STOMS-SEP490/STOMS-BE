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
    public class UserRepository : EntityRepository<User>, IUserRepository
    {
        private readonly STOMSContext _dbContext;

        public UserRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<User> Items, int Total)>
GetPagedWithDetailsAsync(
    User? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.Users
                .AsNoTracking()

                // ===== Include navigation =====
                .Include(x => x.Role)

                .Include(x => x.Member)

                .Include(x => x.UserSkills)

                .Include(x => x.Notifications)
                .Include(x => x.UserDevices)
                .AsQueryable();

            if (filter != null)
            {
                // ===== UserId =====
                if (filter.UserId > 0)
                {
                    query = query.Where(x =>
                        x.UserId == filter.UserId);
                }

                // ===== Email =====
                if (!string.IsNullOrWhiteSpace(
                        filter.Email))
                {
                    query = query.Where(x =>
                        x.Email.ToLower()
                            .Contains(
                                filter.Email.ToLower()));
                }

                // ===== RoleId =====
                if (filter.RoleId > 0)
                {
                    query = query.Where(x =>
                        x.RoleId == filter.RoleId);
                }

                // ===== IsActive =====
                query = query.Where(x =>
                    x.IsActive == filter.IsActive);

                // ===== CreatedAt =====
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }

                // ===== UpdatedAt =====
                if (filter.UpdatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.UpdatedAt.HasValue &&
                        x.UpdatedAt.Value.Date ==
                        filter.UpdatedAt.Value.Date);
                }

                // ===== LockedAt =====
                if (filter.LockedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.LockedAt.HasValue &&
                        x.LockedAt.Value.Date ==
                        filter.LockedAt.Value.Date);
                }
            }

            // ===== Total =====
            var total = await query.CountAsync();

            // ===== Paging =====
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

    }
}
