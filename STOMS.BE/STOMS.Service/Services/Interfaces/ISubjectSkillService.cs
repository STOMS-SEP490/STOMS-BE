using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ISubjectSkillService : ICrudService<SubjectSkillBM>
    {
        Task<IReadOnlyList<SubjectSkillBM>> CreateManyForSubjectAsync(long subjectId, IEnumerable<long> skillIds);
        Task<bool> RemoveSkillFromSubjectAsync(long subjectId, long skillId);
        Task<int> RemoveSkillsFromSubjectAsync(long subjectId, IEnumerable<long> skillIds);
        Task<SubjectSkillBM> DeactivateAsync(long subjectId, long skillId);
        Task<SubjectSkillBM> ActivateAsync(long subjectId, long skillId);
        Task<int> DeactivateManyAsync(long subjectId, IEnumerable<long> skillIds);
        Task<int> ActivateManyAsync(long subjectId, IEnumerable<long> skillIds);
    }
}
