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
    public class EventRepository : EntityRepository<Event>, IEventRepository
    {
        private readonly STOMSContext _dbContext;

        public EventRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<Event> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Events
                .Include(x => x.EventSessions)
                    .ThenInclude(es => es.EventSessionSkills)
                    .ThenInclude(ess => ess.Skill)
                .Include(x => x.EventSessions)
                    .ThenInclude(es => es.EventSessionTopics)
                    .ThenInclude(est => est.Topic)
                .Include(x => x.EventSessions)
                    .ThenInclude(es => es.Sessions)
                .Include(x => x.Requests)
                .FirstOrDefaultAsync(x => x.EventId == id);
        }

        public override async Task<(IReadOnlyList<Event> Items, int Total)>
            GetPagedWithDetailsAsync(
                Event? filter,
                int pageNumber,
                int pageSize)
            => await GetPagedWithDetailsAsync(filter, null, pageNumber, pageSize);

        public async Task<(IReadOnlyList<Event> Items, int Total)> GetPagedWithDetailsAsync(
            Event? filter,
            bool? isActiveFilter,
            int pageNumber,
            int pageSize)
        {
            var query = _dbContext.Events
                .AsNoTracking()
                .Include(x => x.EventSessions)
                .Include(x => x.Requests)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo EventId
                if (filter.EventId > 0)
                {
                    query = query.Where(x =>
                        x.EventId == filter.EventId);
                }

                // Filter theo EventCode (contains)
                if (!string.IsNullOrEmpty(filter.EventCode))
                {
                    query = query.Where(x =>
                        x.EventCode.Contains(filter.EventCode));
                }

                // Filter theo EventName (contains)
                if (!string.IsNullOrEmpty(filter.EventName))
                {
                    query = query.Where(x =>
                        x.EventName.Contains(filter.EventName));
                }

                // Filter theo Description
                if (!string.IsNullOrWhiteSpace(filter.Description))
                {
                    query = query.Where(x =>
                        x.Description.ToLower()
                        .Contains(filter.Description.ToLower()));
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

                // Filter theo Duration
                if (filter.Duration != default)
                {
                    query = query.Where(x =>
                        x.Duration == filter.Duration);
                }

                // Filter theo NumberOfSession
                if (filter.NumberOfSession > 0)
                {
                    query = query.Where(x =>
                        x.NumberOfSession == filter.NumberOfSession);
                }
            }

            if (isActiveFilter.HasValue)
            {
                var active = isActiveFilter.Value;
                query = query.Where(x => x.IsActive == active);
            }

            // Tổng record
            var total = await query.CountAsync();

            // Paging + sort mới nhất theo CreatedAt
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }
        public async Task<bool> IsEventCodeExistAsync(string eventCode, long? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(eventCode))
                return false;

            return await _dbContext.Events
                .AnyAsync(e =>
                    e.EventCode == eventCode &&
                    (!excludeId.HasValue || e.EventId != excludeId.Value));
        }

    }
}
