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
    public class EventSessionRepository : EntityRepository<EventSession>, IEventSessionRepository
    {
        private readonly STOMSContext _dbContext;

        public EventSessionRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<EventSession> Items, int Total)>
GetPagedWithDetailsAsync(
    EventSession? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.EventSessions
                .AsNoTracking()
                .Include(x => x.Event)
                .Include(x => x.EventSessionSkills)
                .Include(x => x.EventSessionTopics)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo EventSessionId
                if (filter.EventSessionId > 0)
                {
                    query = query.Where(x =>
                        x.EventSessionId == filter.EventSessionId);
                }

                // Filter theo Title (contains)
                if (!string.IsNullOrEmpty(filter.Title))
                {
                    query = query.Where(x =>
                        x.Title.Contains(filter.Title));
                }

                // Filter theo Description (contains)
                if (!string.IsNullOrEmpty(filter.Description))
                {
                    query = query.Where(x =>
                        x.Description.Contains(filter.Description));
                }

                // Filter theo EventId (FK)
                if (filter.EventId.HasValue && filter.EventId > 0)
                {
                    query = query.Where(x =>
                        x.EventId == filter.EventId);
                }

                // Filter theo Duration
                if (filter.Duration.HasValue)
                {
                    query = query.Where(x =>
                        x.Duration == filter.Duration);
                }

                // Filter theo SessionNo
                if (filter.SessionNo.HasValue && filter.SessionNo > 0)
                {
                    query = query.Where(x =>
                        x.SessionNo == filter.SessionNo);
                }

                // Filter theo CreatedAt
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }

                // Filter theo UpdatedAt
                if (filter.UpdatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.UpdatedAt.HasValue &&
                        x.UpdatedAt.Value.Date ==
                        filter.UpdatedAt.Value.Date);
                }
            }

            // Tổng record
            var total = await query.CountAsync();

            // Paging + sort mới nhất
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<IReadOnlyList<EventSession>> GetByEventOrderedAsync(long eventId)
        {
            return await _dbContext.EventSessions
                .AsNoTracking()
                .Where(es => es.EventId == eventId)
                .OrderBy(es => es.SessionNo)
                .ToListAsync();
        }

        public async Task<int> CountSessionByEventIdAsync(long eventId)
        {
            return await _dbContext.EventSessions
                .AsNoTracking()
                .CountAsync(es => es.EventId == eventId);
        }

    }
}
