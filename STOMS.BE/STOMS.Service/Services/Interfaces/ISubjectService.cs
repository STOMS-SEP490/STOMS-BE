using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ISubjectService : ICrudService<SubjectBM>
    {
        Task<SubjectBM> DeactivateAsync(long id, long memberId);
        Task<SubjectBM> ActivateAsync(long id, long memberId);
        Task<SubjectBM> AssignTopicAsync(long subjectId, long? topicId);
        Task<SubjectBM> CreateAsync(SubjectBM model, long memberId);

        Task<SubjectBM> UpdateAsync(long id, SubjectBM model, long memberId);
        Task<bool> DeleteAsync(long id, long memberId);
    }
}
