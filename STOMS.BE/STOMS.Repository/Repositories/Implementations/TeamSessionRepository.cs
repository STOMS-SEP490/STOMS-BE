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
                // ===== TeamId =====
                if (filter.TeamId > 0)
                {
                    query = query.Where(x =>
                        x.TeamId ==
                        filter.TeamId);
                }

                // ===== SessionId =====
                if (filter.SessionId > 0)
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
                .OrderByDescending(x => x.TeamId)
                .ThenByDescending(x => x.SessionId)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<TeamSession?> GetByKeyAsync(long teamId, long sessionId, bool includeDetails = true)
        {
            var query = _dbContext.TeamSessions.AsQueryable();

            if (includeDetails)
            {
                query = query
                    .Include(x => x.Team)
                    .Include(x => x.Session);
            }

            return await query.FirstOrDefaultAsync(x =>
                x.TeamId == teamId &&
                x.SessionId == sessionId);
        }

        public async Task<IReadOnlyList<TeamSession>> GetBySessionAsync(long sessionId)
        {
            return await _dbContext.TeamSessions
                .Include(x => x.Team)
                .Where(x => x.SessionId == sessionId)
                .ToListAsync();
        }

        public Task<int> CountBySessionAsync(long sessionId)
        {
            return _dbContext.TeamSessions.CountAsync(x => x.SessionId == sessionId);
        }

    }
}
