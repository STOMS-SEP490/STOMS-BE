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
    public class AuditLogRepository : EntityRepository<AuditLog>, IAuditLogRepository
    {
        private readonly STOMSContext _dbContext;

        public AuditLogRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }
        public override async Task<(IReadOnlyList<AuditLog> Items, int Total)>
    GetPagedWithDetailsAsync(
        AuditLog? filter,
        int pageNumber,
        int pageSize)
        {
            var query = _dbContext.AuditLogs
                .AsNoTracking()
                .Include(x => x.User)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo LogId
                if (filter.LogId > 0)
                    query = query.Where(x => x.LogId == filter.LogId);

                // Filter theo UserId
                if (filter.UserId > 0)
                    query = query.Where(x => x.UserId == filter.UserId);

                // Filter theo Action
                if (!string.IsNullOrWhiteSpace(filter.Action))
                {
                    query = query.Where(x =>
                        x.Action.ToLower()
                        .Contains(filter.Action.ToLower()));
                }

                // Filter theo EntityType
                if (!string.IsNullOrWhiteSpace(filter.EntityType))
                {
                    query = query.Where(x =>
                        x.EntityType.ToLower()
                        .Contains(filter.EntityType.ToLower()));
                }

                // Filter theo EntityId
                if (filter.EntityId.HasValue && filter.EntityId > 0)
                {
                    query = query.Where(x =>
                        x.EntityId == filter.EntityId);
                }

                // Filter theo Description
                if (!string.IsNullOrWhiteSpace(filter.Description))
                {
                    query = query.Where(x =>
                        x.Description.ToLower()
                        .Contains(filter.Description.ToLower()));
                }

                // Filter theo CreatedAt (so sánh theo ngày)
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

            // Paging
            var items = await query
                .OrderByDescending(x => x.CreatedAt) // log thường sort mới nhất trước
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

    }
}
