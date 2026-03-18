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

                // Filter theo EntityType (SMALLINT enum)
                if (filter.EntityType > 0)
                {
                    query = query.Where(x =>
                        x.EntityType == filter.EntityType);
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

        public async Task<(IReadOnlyList<AuditLog> Items, int Total)> GetPagedAsync(
    AuditLog? filter,
    DateTime? fromDate,
    DateTime? toDate,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.AuditLogs
                .AsNoTracking()
                .AsQueryable();

            if (filter != null)
            {
                // Filter LogId
                if (filter.LogId > 0)
                {
                    query = query.Where(x => x.LogId == filter.LogId);
                }

                // Filter UserId
                if (filter.UserId > 0)
                {
                    query = query.Where(x => x.UserId == filter.UserId);
                }

                // Filter EntityType
                if (filter.EntityType > 0)
                {
                    query = query.Where(x => x.EntityType == filter.EntityType);
                }

                // Filter EntityId
                if (filter.EntityId.HasValue)
                {
                    query = query.Where(x => x.EntityId == filter.EntityId);
                }

                // Filter theo Action
                if (!string.IsNullOrWhiteSpace(filter.Action))
                {
                    query = query.Where(x =>
                        EF.Functions.ILike(x.Action, $"%{filter.Action}%"));
                }

                // Filter theo Description
                if (!string.IsNullOrWhiteSpace(filter.Description))
                {
                    query = query.Where(x =>
                        EF.Functions.ILike(x.Description, $"%{filter.Description}%"));
                }

                // Filter exact CreatedAt (nếu cần)
                //if (filter.CreatedAt.HasValue)
                //{
                //    query = query.Where(x =>
                //        x.CreatedAt.HasValue &&
                //        x.CreatedAt.Value.Date == filter.CreatedAt.Value.Date);
                //}
            }

            // Filter FromDate
            if (fromDate.HasValue)
            {
                query = query.Where(x => x.CreatedAt >= fromDate);
            }

            // Filter ToDate
            if (toDate.HasValue)
            {
                query = query.Where(x => x.CreatedAt <= toDate);
            }

            var total = await query.CountAsync();

            var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new AuditLog
            {
                LogId = x.LogId,
                UserId = x.UserId,
                Action = x.Action,
                EntityType = x.EntityType,
                EntityId = x.EntityId,
                Description = x.Description,
                CreatedAt = x.CreatedAt,

                User = new User
                {
                    UserId = x.User.UserId,
                    Email = x.User.Email,

                    Member = x.User.Member == null ? null : new Member
                    {
                        MemberId = x.User.Member.MemberId,
                        FullName = x.User.Member.FullName,
                        AvatarUrl = x.User.Member.AvatarUrl,
                        Phone = x.User.Member.Phone,
                    }
                }
            })
        .ToListAsync();

            return (items, total);
        }

        public async Task AddAuditLogAsync(long userId, short entityType, string action, string description, long? entityId = null)
        {
            var log = new AuditLog
            {
                UserId = userId,
                EntityType = entityType,
                EntityId = entityId,
                Action = action,
                Description = description,
            };

            await _dbContext.AuditLogs.AddAsync(log);
        }
    }
}
