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
    public class TeamTopicRepository : EntityRepository<TeamTopic>, ITeamTopicRepository
    {
        private readonly STOMSContext _dbContext;

        public TeamTopicRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<TeamTopic> Items, int Total)>
GetPagedWithDetailsAsync(
    TeamTopic? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.TeamTopics
                .AsNoTracking()
                .Where(x => x.IsActive)
                // ===== Include navigation =====
                .Include(x => x.Team)
                .Include(x => x.Topic)
                .AsQueryable();

            if (filter != null)
            {
                // ===== TeamId =====
                if (filter.TeamId > 0)
                {
                    query = query.Where(x =>
                        x.TeamId == filter.TeamId);
                }

                // ===== TopicId =====
                if (filter.TopicId > 0)
                {
                    query = query.Where(x =>
                        x.TopicId == filter.TopicId);
                }

                // ===== CreatedAt =====
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }
            }

            // ===== Total =====
            var total = await query.CountAsync();

            // ===== Paging =====
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.TeamId)
                .ThenByDescending(x => x.TopicId)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<TeamTopic?> GetByCompositeKeyAsync(long teamId, long topicId, bool trackChanges = false)
        {
            var query = _dbContext.TeamTopics
                .Include(x => x.Team)
                .Include(x => x.Topic)
                .Where(x => x.TeamId == teamId && x.TopicId == topicId && x.IsActive);

            if (!trackChanges)
                query = query.AsNoTracking();

            return await query.FirstOrDefaultAsync();
        }

        public async Task<TeamTopic?> GetInactiveByCompositeKeyAsync(long teamId, long topicId, bool trackChanges = false)
        {
            var query = _dbContext.TeamTopics
                .Include(x => x.Team)
                .Include(x => x.Topic)
                .Where(x => x.TeamId == teamId && x.TopicId == topicId && !x.IsActive);

            if (!trackChanges)
                query = query.AsNoTracking();

            return await query.FirstOrDefaultAsync();
        }

        public async Task<List<TeamTopic>> GetManyAsync(long teamId, IEnumerable<long> topicIds, bool trackChanges = true)
        {
            var ids = topicIds?.Distinct().ToList() ?? new List<long>();
            if (ids.Count == 0)
                return new List<TeamTopic>();

            var query = _dbContext.TeamTopics
                .Include(x => x.Team)
                .Include(x => x.Topic)
                .Where(tt => tt.TeamId == teamId && ids.Contains(tt.TopicId));

            if (!trackChanges)
                query = query.AsNoTracking();

            return await query.ToListAsync();
        }

        public async Task<int> DeactivateAllByTopicIdAsync(long topicId)
        {
            var toDeactivate = await _dbContext.TeamTopics
                .Where(tt => tt.TopicId == topicId && tt.IsActive)
                .ToListAsync();
            foreach (var tt in toDeactivate)
            {
                tt.IsActive = false;
                Update(tt);
            }
            return toDeactivate.Count;
        }

        public async Task<bool> ExistsByTopicIdAsync(long topicId)
        {
            return await _dbContext.TeamTopics
                .AsNoTracking()
                .AnyAsync(x => x.TopicId == topicId);
        }
    }
}
