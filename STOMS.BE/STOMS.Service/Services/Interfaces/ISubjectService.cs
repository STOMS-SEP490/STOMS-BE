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
        Task<SubjectBM> DeactivateAsync(long id);
        Task<SubjectBM> ActivateAsync(long id);
        Task<SubjectBM> AssignTopicAsync(long subjectId, long? topicId);
    }
}
