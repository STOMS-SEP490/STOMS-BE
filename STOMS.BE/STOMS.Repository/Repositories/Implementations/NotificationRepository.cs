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
    public class NotificationRepository : EntityRepository<Notification>, INotificationRepository
    {
        private readonly STOMSContext _dbContext;

        public NotificationRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }
        public override async Task<(IReadOnlyList<Notification> Items, int Total)>
GetPagedWithDetailsAsync(
    Notification? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.Notifications
                .AsNoTracking()
                .Include(x => x.Member)
                .AsQueryable();

            if (filter != null)
            {
                // ===== ID =====
                if (filter.NotificationId > 0)
                {
                    query = query.Where(x =>
                        x.NotificationId == filter.NotificationId);
                }

                if (filter.MemberId > 0)
                {
                    query = query.Where(x =>
                        x.MemberId == filter.MemberId);
                }

                // ===== String =====
                if (!string.IsNullOrWhiteSpace(filter.Type))
                {
                    query = query.Where(x =>
                        x.Type.ToLower()
                        .Contains(filter.Type.ToLower()));
                }

                if (!string.IsNullOrWhiteSpace(filter.Title))
                {
                    query = query.Where(x =>
                        x.Title.ToLower()
                        .Contains(filter.Title.ToLower()));
                }

                if (!string.IsNullOrWhiteSpace(filter.Message))
                {
                    query = query.Where(x =>
                        x.Message.ToLower()
                        .Contains(filter.Message.ToLower()));
                }

                // ===== IsRead (sentinel on ReadAt) =====
                if (filter.ReadAt.HasValue)
                {
                    if (filter.ReadAt.Value == DateTime.MaxValue)
                        query = query.Where(x => x.ReadAt.HasValue);
                    else if (filter.ReadAt.Value == DateTime.MinValue)
                        query = query.Where(x => !x.ReadAt.HasValue);
                }
            }

            // ===== Total =====
            var total = await query.CountAsync();

            // ===== Paging + Sort mới nhất =====
            var items = await query
            .OrderBy(x => x.ReadAt.HasValue)          // false (chưa đọc) lên trước
            .ThenByDescending(x => x.CreatedAt)       // mới nhất trước
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

            return (items, total);
        }

        public async Task<bool> ExistsByTypeAndMemberIdsAsync(string type, IReadOnlyList<long> memberIds)
        {
            if (string.IsNullOrWhiteSpace(type) || memberIds == null || memberIds.Count == 0)
                return false;

            return await _dbContext.Notifications
                .AsNoTracking()
                .AnyAsync(n => n.Type == type && memberIds.Contains(n.MemberId));
        }
        public async Task<int> MarkAllAsReadAsync(long memberId, DateTime? now)
        {
          
            var affectedRows = await _dbContext.Notifications
                .Where(x => x.MemberId == memberId && x.ReadAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(n => n.ReadAt, now));

            return affectedRows;
        }
    }
}
