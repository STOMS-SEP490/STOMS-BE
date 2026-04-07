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
    public class EventSessionTopicRepository : EntityRepository<EventSessionTopic>, IEventSessionTopicRepository
    {
        private readonly STOMSContext _dbContext;

        public EventSessionTopicRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<EventSessionTopic> Items, int Total)>
GetPagedWithDetailsAsync(
    EventSessionTopic? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.EventSessionTopics
                .AsNoTracking()
                .Where(x => x.IsActive)
                .Include(x => x.EventSession)
                .Include(x => x.Topic)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo EventSessionId
                if (filter.EventSessionId > 0)
                {
                    query = query.Where(x =>
                        x.EventSessionId == filter.EventSessionId);
                }

                // Filter theo TopicId
                if (filter.TopicId > 0)
                {
                    query = query.Where(x =>
                        x.TopicId == filter.TopicId);
                }

                // Filter theo CreatedAt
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

            // Paging + sort mới nhất
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<EventSessionTopic?> GetByCompositeKeyAsync(long eventSessionId, long topicId, bool trackChanges = false)
        {
            var query = _dbContext.EventSessionTopics
                .Include(x => x.EventSession)
                .Include(x => x.Topic)
                .Where(x => x.EventSessionId == eventSessionId && x.TopicId == topicId && x.IsActive);

            if (!trackChanges)
                query = query.AsNoTracking();

            return await query.FirstOrDefaultAsync();
        }

        public async Task<int> DeactivateAllByTopicIdAsync(long topicId)
        {
            var toDeactivate = await _dbContext.EventSessionTopics
                .Where(est => est.TopicId == topicId && est.IsActive)
                .ToListAsync();
            foreach (var est in toDeactivate)
            {
                est.IsActive = false;
                Update(est);
            }
            return toDeactivate.Count;
        }

        public async Task<bool> ExistsByTopicIdAsync(long topicId)
        {
            return await _dbContext.EventSessionTopics
                .AsNoTracking()
                .AnyAsync(x => x.TopicId == topicId);
        }
    }
}
