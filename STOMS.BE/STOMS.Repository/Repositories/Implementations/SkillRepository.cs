using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;

namespace STOMS.Repository.Repositories.Implementations
{
    public class SkillRepository : EntityRepository<Skill>, ISkillRepository
    {
        private readonly STOMSContext _dbContext;

        public SkillRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<Skill> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Skills
                .AsNoTracking()
                .Include(x => x.EventSessionSkills)
                    .ThenInclude(ess => ess.EventSession)
                        .ThenInclude(es => es.Event)
                .Include(x => x.SubjectSkills)
                    .ThenInclude(ss => ss.Subject)
                .Include(x => x.MemberSkills)
                    .ThenInclude(ms => ms.Member)
                        .ThenInclude(m => m.User)
                            .ThenInclude(u => u.Role)
                .FirstOrDefaultAsync(x => x.SkillId == id);
        }

        public override async Task<(IReadOnlyList<Skill> Items, int Total)>
            GetPagedWithDetailsAsync(
                Skill? filter,
                int pageNumber,
                int pageSize)
            => await GetPagedWithDetailsAsync(filter, null, pageNumber, pageSize);

        public async Task<(IReadOnlyList<Skill> Items, int Total)>
            GetPagedWithDetailsAsync(
                Skill? filter,
                bool? isActive,
                int pageNumber,
                int pageSize)
        {
            var query = _dbContext.Skills
                .AsNoTracking()
                .AsQueryable();

            query = ApplySkillFilters(query, filter, isActive);

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        private static IQueryable<Skill> ApplySkillFilters(
            IQueryable<Skill> query,
            Skill? filter,
            bool? isActive)
        {
            if (isActive.HasValue)
                query = query.Where(x => x.IsActive == isActive.Value);

            if (filter == null)
                return query;

            if (filter.SkillId > 0)
                query = query.Where(x => x.SkillId == filter.SkillId);

            if (!string.IsNullOrWhiteSpace(filter.SkillName))
            {
                query = query.Where(x =>
                    x.SkillName.ToLower()
                        .Contains(filter.SkillName.ToLower()));
            }

            if (!string.IsNullOrWhiteSpace(filter.Description))
            {
                query = query.Where(x =>
                    x.Description.ToLower()
                        .Contains(filter.Description.ToLower()));
            }

            if (filter.CreatedAt.HasValue)
            {
                query = query.Where(x =>
                    x.CreatedAt.HasValue &&
                    x.CreatedAt.Value.Date == filter.CreatedAt.Value.Date);
            }

            return query;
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
