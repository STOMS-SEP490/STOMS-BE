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
    public class AuthSessionRepository : EntityRepository<AuthSession>, IAuthSessionRepository
    {
        private readonly STOMSContext _dbContext;

        public AuthSessionRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }
        public override async Task<(IReadOnlyList<AuthSession> Items, int Total)>
    GetPagedWithDetailsAsync(
        AuthSession? filter,
        int pageNumber,
        int pageSize)
        {
            var query = _dbContext.AuthSessions
                .AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.UserDevice)

                .AsQueryable();

            if (filter != null)
            {
                // Filter theo AuthSessionId
                if (filter.AuthSessionId > 0)
                    query = query.Where(x =>
                        x.AuthSessionId == filter.AuthSessionId);

                // Filter theo UserId
                if (filter.UserId > 0)
                    query = query.Where(x =>
                        x.UserId == filter.UserId);

                // Filter theo UserDeviceId
                if (filter.UserDeviceId > 0)
                    query = query.Where(x =>
                        x.UserDeviceId == filter.UserDeviceId);

                // Filter theo RefreshTokenHash
                if (!string.IsNullOrWhiteSpace(filter.RefreshTokenHash))
                {
                    query = query.Where(x =>
                        x.RefreshTokenHash.ToLower()
                        .Contains(filter.RefreshTokenHash.ToLower()));
                }

                // Filter theo RevokeReason
                if (!string.IsNullOrWhiteSpace(filter.RevokeReason))
                {
                    query = query.Where(x =>
                        x.RevokeReason.ToLower()
                        .Contains(filter.RevokeReason.ToLower()));
                }

                // Filter theo ExpiresAt (date)
                if (filter.ExpiresAt.HasValue)
                {
                    query = query.Where(x =>
                        x.ExpiresAt.HasValue &&
                        x.ExpiresAt.Value.Date ==
                        filter.ExpiresAt.Value.Date);
                }

                // Filter theo RevokedAt (date)
                if (filter.RevokedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.RevokedAt.HasValue &&
                        x.RevokedAt.Value.Date ==
                        filter.RevokedAt.Value.Date);
                }

                // Filter theo CreatedAt (date)
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }

                // Filter theo LastUsedAt (date)
                if (filter.LastUsedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.LastUsedAt.HasValue &&
                        x.LastUsedAt.Value.Date ==
                        filter.LastUsedAt.Value.Date);
                }
            }

            // Tổng record
            var total = await query.CountAsync();

            // Paging + sort session mới nhất
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public Task<AuthSession?> GetActiveByDeviceAsync(Guid deviceUid, DateTime now)
        {
            return _dbContext.AuthSessions
                .Include(x => x.User)
                .Where(x =>
                    x.UserDevice.DeviceUid == deviceUid &&
                    x.RevokedAt == null &&
                    x.ExpiresAt.HasValue &&
                    x.ExpiresAt.Value > now)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();
        }

        public Task<AuthSession?> GetActiveByUserAndDeviceAsync(long userId, Guid deviceUid, DateTime now)
        {
            return _dbContext.AuthSessions
                .Where(x =>
                    x.UserId == userId &&
                    x.UserDevice.DeviceUid == deviceUid &&
                    x.RevokedAt == null &&
                    x.ExpiresAt.HasValue &&
                    x.ExpiresAt.Value > now)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();
        }

        public Task<List<AuthSession>> GetAllActiveByUserDeviceIdAsync(long userDeviceId, DateTime now)
        {
            return _dbContext.AuthSessions
                .Where(x =>
                    x.UserDeviceId == userDeviceId &&
                    x.RevokedAt == null &&
                    x.ExpiresAt.HasValue &&
                    x.ExpiresAt.Value > now)
                .ToListAsync();
        }

    }
}
