using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ISubjectSessionRepository : IEntityRepository<SubjectSession>
    {
        Task<IReadOnlyList<SubjectSession>> GetBySubjectOrderedAsync(long subjectId);
        Task<int> CountSessionBySubjectIdAsync(long subjectId);
        Task DeleteAllBySubjectIdAsync(long subjectId);
        Task<int> GenerateSessionNoAsync(long subjectId, int? sessionNo);
    }
}
