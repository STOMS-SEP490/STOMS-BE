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
    public class EventSessionSkillRepository : EntityRepository<EventSessionSkill>, IEventSessionSkillRepository
    {
        private readonly STOMSContext _dbContext;

        public EventSessionSkillRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }
        public override async Task<(IReadOnlyList<EventSessionSkill> Items, int Total)>
GetPagedWithDetailsAsync(
    EventSessionSkill? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.EventSessionSkills
                .AsNoTracking()
                .Where(x => x.IsActive)
                .Include(x => x.EventSession)
                .Include(x => x.Skill)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo EventSessionId
                if (filter.EventSessionId > 0)
                {
                    query = query.Where(x =>
                        x.EventSessionId == filter.EventSessionId);
                }

                // Filter theo SkillId
                if (filter.SkillId > 0)
                {
                    query = query.Where(x =>
                        x.SkillId == filter.SkillId);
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

        public async Task<EventSessionSkill?> GetByCompositeKeyAsync(long eventSessionId, long skillId, bool trackChanges = false)
        {
            var query = _dbContext.EventSessionSkills
                .Include(x => x.EventSession)
                .Include(x => x.Skill)
                .Where(x => x.EventSessionId == eventSessionId && x.SkillId == skillId && x.IsActive);

            if (!trackChanges)
                query = query.AsNoTracking();

            return await query.FirstOrDefaultAsync();
        }

        public async Task<int> DeactivateAllBySkillIdAsync(long skillId)
        {
            var toDeactivate = await _dbContext.EventSessionSkills
                .Where(ess => ess.SkillId == skillId && ess.IsActive)
                .ToListAsync();
            foreach (var ess in toDeactivate)
            {
                ess.IsActive = false;
                Update(ess);
            }
            return toDeactivate.Count;
        }

        public async Task<int> CountBySkillIdAsync(long skillId)
        {
            return await _dbContext.EventSessionSkills
                .AsNoTracking()
                .CountAsync(x => x.SkillId == skillId && x.IsActive);
        }
    }
}
