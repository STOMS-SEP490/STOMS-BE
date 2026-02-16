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
    public class TeamSessionRepository : EntityRepository<TeamSession>, ITeamSessionRepository
    {
        private readonly STOMSContext _dbContext;

        public TeamSessionRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }
        public override async Task<(IReadOnlyList<TeamSession> Items, int Total)>
GetPagedWithDetailsAsync(
    TeamSession? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.TeamSessions
                .AsNoTracking()

                // ===== Include navigation =====
                .Include(x => x.Team)

                .Include(x => x.Session)

                .AsQueryable();

            if (filter != null)
            {
                // ===== TeamSessionId =====
                if (filter.TeamSessionId > 0)
                {
                    query = query.Where(x =>
                        x.TeamSessionId ==
                        filter.TeamSessionId);
                }

                // ===== TeamId =====
                if (filter.TeamId.HasValue &&
                    filter.TeamId > 0)
                {
                    query = query.Where(x =>
                        x.TeamId ==
                        filter.TeamId);
                }

                // ===== SessionId =====
                if (filter.SessionId.HasValue &&
                    filter.SessionId > 0)
                {
                    query = query.Where(x =>
                        x.SessionId ==
                        filter.SessionId);
                }

                // ===== TeachersRequired =====
                if (filter.TeachersRequired.HasValue &&
                    filter.TeachersRequired >= 0)
                {
                    query = query.Where(x =>
                        x.TeachersRequired ==
                        filter.TeachersRequired);
                }

                // ===== TasRequired =====
                if (filter.TasRequired.HasValue &&
                    filter.TasRequired >= 0)
                {
                    query = query.Where(x =>
                        x.TasRequired ==
                        filter.TasRequired);
                }
            }

            // ===== Total =====
            var total = await query.CountAsync();

            // ===== Paging =====
            var items = await query
                .OrderByDescending(x => x.TeamSessionId)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

    }
}
