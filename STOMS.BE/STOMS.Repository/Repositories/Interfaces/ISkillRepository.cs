using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ISkillRepository : IEntityRepository<Skill>
    {
        Task<bool> IsSkillNameExistsAsync(string skillName, long? excludeId = null);

        Task<(IReadOnlyList<Skill> Items, int Total)> GetPagedWithDetailsAsync(
            Skill? filter,
            bool? isActive,
            int pageNumber,
            int pageSize);
    }
}
