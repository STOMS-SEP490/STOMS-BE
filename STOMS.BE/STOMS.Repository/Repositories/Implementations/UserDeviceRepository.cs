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
    public class UserDeviceRepository : EntityRepository<UserDevice>, IUserDeviceRepository
    {
        private readonly STOMSContext _dbContext;

        public UserDeviceRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<UserDevice> Items, int Total)>
GetPagedWithDetailsAsync(
    UserDevice? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.UserDevices
                .AsNoTracking()

                // ===== Include navigation =====

                .Include(x => x.AuthSessions)

                .AsQueryable();

            if (filter != null)
            {
                // ===== UserDeviceId =====
                if (filter.UserDeviceId > 0)
                {
                    query = query.Where(x =>
                        x.UserDeviceId == filter.UserDeviceId);
                }

                // ===== UserId =====
                if (filter.UserId > 0)
                {
                    query = query.Where(x =>
                        x.UserId == filter.UserId);
                }

                // ===== DeviceUid =====
                if (filter.DeviceUid != Guid.Empty)
                {
                    query = query.Where(x =>
                        x.DeviceUid == filter.DeviceUid);
                }

                // ===== Platform =====
                if (!string.IsNullOrWhiteSpace(
                        filter.Platform))
                {
                    query = query.Where(x =>
                        x.Platform.ToLower()
                            .Contains(
                                filter.Platform.ToLower()));
                }

                // ===== DeviceName =====
                if (!string.IsNullOrWhiteSpace(
                        filter.DeviceName))
                {
                    query = query.Where(x =>
                        x.DeviceName.ToLower()
                            .Contains(
                                filter.DeviceName.ToLower()));
                }


                // ===== IsActive =====
                query = query.Where(x =>
                    x.IsActive == filter.IsActive);

                // ===== LastSeenAt =====
                if (filter.LastSeenAt.HasValue)
                {
                    query = query.Where(x =>
                        x.LastSeenAt.HasValue &&
                        x.LastSeenAt.Value.Date ==
                        filter.LastSeenAt.Value.Date);
                }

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

        public Task<UserDevice?> GetByUserAndDeviceUidAsync(long userId, Guid deviceUid)
        {
            // Trả về entity được tracking để service có thể cập nhật và SaveChanges.
            return _dbContext.UserDevices
                .FirstOrDefaultAsync(x => x.UserId == userId && x.DeviceUid == deviceUid);
        }

        public async Task<Dictionary<long, List<string>>> GetActiveFcmTokensByUserIdsAsync(List<long> userIds)
        {
            var devices = await _dbContext.UserDevices
                .AsNoTracking()
                .Where(d => userIds.Contains(d.UserId) &&
                            d.IsActive &&
                            !string.IsNullOrEmpty(d.FcmToken))
                .Select(d => new { d.UserId, d.FcmToken })
                .ToListAsync();

            return devices
                .GroupBy(x => x.UserId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(x => x.FcmToken!).Distinct().ToList()
                );
        }
    }
}
