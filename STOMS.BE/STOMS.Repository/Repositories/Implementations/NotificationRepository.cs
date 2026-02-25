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

                // ===== Date =====
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }

                if (filter.ReadAt.HasValue)
                {
                    query = query.Where(x =>
                        x.ReadAt.HasValue &&
                        x.ReadAt.Value.Date ==
                        filter.ReadAt.Value.Date);
                }
            }

            // ===== Total =====
            var total = await query.CountAsync();

            // ===== Paging + Sort mới nhất =====
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

    }
}
