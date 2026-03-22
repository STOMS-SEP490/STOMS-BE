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
    public class SubjectSkillRepository : EntityRepository<SubjectSkill>, ISubjectSkillRepository
    {
        private readonly STOMSContext _dbContext;

        public SubjectSkillRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<SubjectSkill> Items, int Total)>
GetPagedWithDetailsAsync(
    SubjectSkill? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.SubjectSkills
                .AsNoTracking()

                // ===== Include navigation =====
                .Include(x => x.Subject)
                .Include(x => x.Skill)

                .AsQueryable();

            if (filter != null)
            {
                // ===== SubjectId =====
                if (filter.SubjectId > 0)
                {
                    query = query.Where(x =>
                        x.SubjectId == filter.SubjectId);
                }

                // ===== SkillId =====
                if (filter.SkillId > 0)
                {
                    query = query.Where(x =>
                        x.SkillId == filter.SkillId);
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
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<int> DeactivateAllBySkillIdAsync(long skillId)
        {
            var toDeactivate = await _dbContext.SubjectSkills
                .Where(ss => ss.SkillId == skillId && ss.IsActive)
                .ToListAsync();
            foreach (var ss in toDeactivate)
            {
                ss.IsActive = false;
                Update(ss);
            }
            return toDeactivate.Count;
        }
        public async Task<int> CountBySkillIdAsync(long skillId)
        {
            return await _dbContext.SubjectSkills
                .AsNoTracking()
                .CountAsync(x => x.SkillId == skillId && x.IsActive);
        }
    }
}
