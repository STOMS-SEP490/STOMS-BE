using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ISubjectSessionService : ICrudService<SubjectSessionBM>
    {
        Task<SubjectSessionBM> CreateAsync(SubjectSessionBM model, long memberId);
        Task<SubjectSessionBM> UpdateAsync(long id, SubjectSessionBM model, long memberId);
        Task<bool> DeleteAsync(long id, long memberId);
    }
}
