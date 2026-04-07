using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace STOMS.Repository.Repositories.Implementations
{
    public class MemberSkillRepository : EntityRepository<MemberSkill>, IMemberSkillRepository
    {
        private readonly STOMSContext _dbContext;

        public MemberSkillRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<MemberSkill?> GetByCompositeKeyAsync(long memberId, long skillId, bool trackChanges = false)
        {
            var query = _dbContext.MemberSkills
                .Include(x => x.Member)
                .Include(x => x.Skill)
                .Where(x => x.MemberId == memberId && x.SkillId == skillId);
            if (!trackChanges)
                query = query.AsNoTracking();
            return await query.FirstOrDefaultAsync();
        }

        public override async Task<(System.Collections.Generic.IReadOnlyList<MemberSkill> Items, int Total)> GetPagedWithDetailsAsync(
            MemberSkill? filter,
            int pageNumber,
            int pageSize)
        {
            var query = _dbContext.MemberSkills
                .AsNoTracking()
                .Include(x => x.Member)
                .Include(x => x.Skill)
                .AsQueryable();

            if (filter != null)
            {
                if (filter.MemberId > 0)
                    query = query.Where(x => x.MemberId == filter.MemberId);
                if (filter.SkillId > 0)
                    query = query.Where(x => x.SkillId == filter.SkillId);
            }

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<int> DeactivateAllBySkillIdAsync(long skillId)
        {
            var toDeactivate = await _dbContext.MemberSkills
                .Where(ms => ms.SkillId == skillId && ms.IsActive)
                .ToListAsync();
            foreach (var ms in toDeactivate)
            {
                ms.IsActive = false;
                Update(ms);
            }
            return toDeactivate.Count;
        }

        public async Task<int> CountBySkillIdAsync(long skillId)
        {
            return await _dbContext.MemberSkills
                .AsNoTracking()
                .CountAsync(x => x.SkillId == skillId && x.IsActive);
        }

        // Trong MemberSkillRepository
        public async Task<bool> ExistsAsync(long memberId, long skillId)
        {
            return await _dbContext.MemberSkills
                .AnyAsync(ms => ms.MemberId == memberId && ms.SkillId == skillId);
        }

        public async Task<List<MemberSkill>> GetManyAsync(long memberId, IEnumerable<long> skillIds)
        {
            var idList = skillIds?.Distinct().ToList() ?? new List<long>();
            if (idList.Count == 0)
                return new List<MemberSkill>();

            return await _dbContext.MemberSkills
                .Include(ms => ms.Skill) // load thông tin skill để hiển thị tên
                .Where(ms => ms.MemberId == memberId && idList.Contains(ms.SkillId))
                .ToListAsync();
        }
    }
}
