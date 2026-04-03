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
        
        public override async Task<(IReadOnlyList<User> Items, int Total)> GetPagedWithDetailsAsync(User? filter, int pageNumber, int pageSize)
        {
            return await GetPagedWithDetailsAsync(filter, pageNumber, pageSize, isActiveFilter: null);
        }

        public async Task<(IReadOnlyList<User> Items, int Total)> GetPagedWithDetailsAsync(User? filter, int pageNumber, int pageSize, bool? isActiveFilter)
        {
            // GetFilter không trả chi tiết Role, UserDevices, UserSkills, Member (chỉ dữ liệu user)
            var query = _dbContext.Users
                .Include(x => x.Member)
                .AsNoTracking()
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

                // ===== IsActive ===== (bỏ qua ở đây; dùng isActiveFilter bên dưới)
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

            // IsActive: chỉ lọc khi client gửi giá trị; không gửi thì lấy cả true và false
            if (isActiveFilter.HasValue)
            {
                query = query.Where(x => x.IsActive == isActiveFilter.Value);
            }

            // ===== Total =====
            var total = await query.CountAsync();

            // ===== Paging =====
            var items = await query
            .OrderBy(x =>
                x.RoleId == 1 ? 1 :   // Manager
                x.RoleId == 3 ? 2 :   // PC
                x.RoleId == 6 ? 3 :   // EquipMgr
                x.RoleId == 2 ? 4 :   // TL
                x.RoleId == 4 ? 5 :   // Teacher
                x.RoleId == 5 ? 6 :   // TA
                99)
            .ThenByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

            return (items, total);
        }

        public Task<User?> GetByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new ArgumentException("email is required", nameof(email));
            }

            var normalized = email.Trim().ToLower();

            return _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email.ToLower() == normalized);
        }

        public override async Task<User> GetByIdWithDetailsAsync(long id)
        {
            // Include để trả về transactions của ví + member tạo transaction (created_by).
            return await _dbContext.Users
                .AsNoTracking()
                .Include(w => w.Member)
                .Include(w => w.UserDevices)
                .FirstOrDefaultAsync(w => w.UserId == id);
        }
        public async Task<bool> IsEmailExistsAsync(string email, long? excludeUserId = null)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;
            return await _dbContext.Users
                .AsNoTracking()
                .AnyAsync(u =>
                    u.Email== email &&
                    (!excludeUserId.HasValue || u.UserId != excludeUserId.Value)
                );
        }
    }
}
