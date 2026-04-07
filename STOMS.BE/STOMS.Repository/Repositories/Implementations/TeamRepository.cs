using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Implementations
{
    public class TeamRepository : EntityRepository<Team>, ITeamRepository
    {
        private readonly STOMSContext _dbContext;

        public TeamRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<Team> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Teams
                .Include(x => x.TeamSessions)
                .Include(x => x.TeamTopics)
                    .ThenInclude(tt => tt.Topic)
                .Include(x => x.Members)
                 .ThenInclude(x => x.User)
                     .Include(x => x.Members)
                 .ThenInclude(x => x.MemberSkills)
                  .ThenInclude(x => x.Skill)
                .Include(x => x.LeaderMember)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.TeamId == id);
        }

        public override async Task<(IReadOnlyList<Team> Items, int Total)>
GetPagedWithDetailsAsync(
    Team? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.Teams
                .AsNoTracking()
                .Include(x => x.LeaderMember)
                .Include(x => x.TeamSessions)
                .Include(x => x.TeamTopics)
                .AsQueryable();

            if (filter != null)
            {
                // ===== TeamId =====
                if (filter.TeamId > 0)
                {
                    query = query.Where(x =>
                        x.TeamId == filter.TeamId);
                }

                // ===== TeamName =====
                if (!string.IsNullOrWhiteSpace(
                        filter.TeamName))
                {
                    query = query.Where(x =>
                        x.TeamName.ToLower()
                            .Contains(
                                filter.TeamName.ToLower()));
                }

                // ===== LeaderMemberId =====
                if (filter.LeaderMemberId.HasValue &&
                    filter.LeaderMemberId > 0)
                {
                    query = query.Where(x =>
                        x.LeaderMemberId ==
                        filter.LeaderMemberId);
                }

                // ===== CreatedAt =====
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }

                // ===== UpdatedAt =====
                if (filter.UpdatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.UpdatedAt.HasValue &&
                        x.UpdatedAt.Value.Date ==
                        filter.UpdatedAt.Value.Date);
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

        public async Task<IReadOnlyList<Team>> GetTeamsWithMembersAndSkillsAsync(IReadOnlyList<long>? topicIds)
        {
            var query = _dbContext.Teams
                .AsNoTracking()
                .Include(t => t.LeaderMember)
                    .ThenInclude(lm => lm.MemberSkills)
                        .ThenInclude(ms => ms.Skill)
                .Include(t => t.LeaderMember)
                    .ThenInclude(lm => lm.User)
                        .ThenInclude(u => u.Role)
                .Include(t => t.Members)
                    .ThenInclude(m => m.MemberSkills)
                        .ThenInclude(ms => ms.Skill)
                .Include(t => t.Members)
                    .ThenInclude(m => m.User)
                        .ThenInclude(u => u.Role)
                .Include(t => t.TeamTopics)
                    .ThenInclude(tt => tt.Topic)
                .AsQueryable();

            if (topicIds != null && topicIds.Count > 0)
            {
                query = query.Where(t => t.TeamTopics
                    .Any(tt => tt.IsActive && topicIds.Contains(tt.TopicId)));
            }

            return await query.ToListAsync();
        }

        public async Task<Team?> GetTeamDetailAsync(long teamId)
        {
            return await _dbContext.Teams
                .AsNoTracking()
                .Include(x => x.Members)
                    .ThenInclude(m => m.User)
                .Include(x => x.TeamTopics)
                    .ThenInclude(t => t.Topic)
                .FirstOrDefaultAsync(x => x.TeamId == teamId);
        }
        public async Task<Team?> GetByLeaderMemberIdAsync(long leaderMemberId)
        {
            return await _dbContext.Teams
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.LeaderMemberId == leaderMemberId);
        }

        public async Task<bool> IsTeamNameExistsAsync(string teamName, long? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(teamName))
                return false;

            var trimmed = teamName.Trim().ToLower();

            return await _dbContext.Teams
                .AsNoTracking()
                .AnyAsync(t =>
                    t.TeamName.ToLower() == trimmed &&
                    (excludeId == null || t.TeamId != excludeId)
                );
        }
    }
}
