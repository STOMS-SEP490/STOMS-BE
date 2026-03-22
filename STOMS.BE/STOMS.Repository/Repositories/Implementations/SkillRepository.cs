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
    public class SkillRepository : EntityRepository<Skill>, ISkillRepository
    {
        private readonly STOMSContext _dbContext;

        public SkillRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<Skill> Items, int Total)>
GetPagedWithDetailsAsync(
    Skill? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.Skills
                .AsNoTracking()

                // ===== Include navigation =====
                .Include(x => x.EventSessionSkills)
                .Include(x => x.SubjectSkills)
                .Include(x => x.MemberSkills)

                .AsQueryable();

            if (filter != null)
            {
                // ===== SkillId =====
                if (filter.SkillId > 0)
                {
                    query = query.Where(x =>
                        x.SkillId == filter.SkillId);
                }

                // ===== SkillName =====
                if (!string.IsNullOrWhiteSpace(
                        filter.SkillName))
                {
                    query = query.Where(x =>
                        x.SkillName.ToLower()
                            .Contains(
                                filter.SkillName.ToLower()));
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
        public async Task<bool> IsSkillNameExistsAsync(string skillName, long? excludeId = null)
        {
            var query = _dbContext.Skills.AsNoTracking()
                         .Where(s => s.SkillName.ToLower() == skillName.ToLower());

            if (excludeId.HasValue)
                query = query.Where(s => s.SkillId != excludeId.Value);

            return await query.AnyAsync();
        }
    }
}
