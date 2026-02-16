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
    public class UserSkillRepository : EntityRepository<UserSkill>, IUserSkillRepository
    {
        private readonly STOMSContext _dbContext;

        public UserSkillRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<UserSkill> Items, int Total)>
GetPagedWithDetailsAsync(
    UserSkill? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.UserSkills
                .AsNoTracking()

                // ===== Include navigation =====
                .Include(x => x.User)
                .Include(x => x.Skill)

                .AsQueryable();

            if (filter != null)
            {
                // ===== UserId =====
                if (filter.UserId > 0)
                {
                    query = query.Where(x =>
                        x.UserId == filter.UserId);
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

    }
}
