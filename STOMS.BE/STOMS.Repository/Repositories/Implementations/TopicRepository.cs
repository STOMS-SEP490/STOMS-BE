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
    public class TopicRepository : EntityRepository<Topic>, ITopicRepository
    {
        private readonly STOMSContext _dbContext;

        public TopicRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<Topic> Items, int Total)>
GetPagedWithDetailsAsync(
    Topic? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.Topics
                .AsNoTracking()

                // ===== Include navigation =====
                .Include(x => x.EventSessionTopics)

                .Include(x => x.Subjects)

                .Include(x => x.TeamTopics)

                .AsQueryable();

            if (filter != null)
            {
                // ===== TopicId =====
                if (filter.TopicId > 0)
                {
                    query = query.Where(x =>
                        x.TopicId == filter.TopicId);
                }

                // ===== TopicName =====
                if (!string.IsNullOrWhiteSpace(
                        filter.TopicName))
                {
                    query = query.Where(x =>
                        x.TopicName.ToLower()
                            .Contains(
                                filter.TopicName.ToLower()));
                }

                // ===== Description =====
                if (!string.IsNullOrWhiteSpace(
                        filter.Description))
                {
                    query = query.Where(x =>
                        x.Description.ToLower()
                            .Contains(
                                filter.Description.ToLower()));
                }

                // ===== CreatedAt =====
                if (filter.CreatedAt != default)
                {
                    query = query.Where(x =>
                        x.CreatedAt.Date ==
                        filter.CreatedAt.Date);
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
        public async Task<bool> IsTopicNameExistsAsync(string topicName, long? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(topicName))
                return false;

            var query = _dbContext.Topics.AsNoTracking()
                .Where(x => x.TopicName == topicName);

            // Nếu là update → loại trừ chính nó
            if (excludeId.HasValue)
            {
                query = query.Where(x => x.TopicId != excludeId.Value);
            }

            return await query.AnyAsync();
        }
    }
}
