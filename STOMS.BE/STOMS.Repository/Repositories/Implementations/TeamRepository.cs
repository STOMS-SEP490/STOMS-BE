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
                .Include(x => x.Members)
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

    }
}
