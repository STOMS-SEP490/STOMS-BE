using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ISubjectSkillRepository : IEntityRepository<SubjectSkill>
    {
        /// <summary>Deactivate all SubjectSkill rows for the given skill. Returns number of rows updated.</summary>
        Task<int> DeactivateAllBySkillIdAsync(long skillId);
        Task<int> CountBySkillIdAsync(long skillId);

    }
}
