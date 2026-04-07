using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ICourseService : ICrudService<CourseBM>
    {
        Task<CourseBM> CreateAsync(CourseBM model, long CurrentUserId);
        Task<CourseBM> DeactivateAsync(long id, long CurrentUserId);
        Task<CourseBM> ActivateAsync(long id, long CurrentUserId);
        Task<CourseBM> UpdateAsync(long id, CourseBM model, long CurrentUserId);
        Task<bool> DeleteAsync(long courseId, long userId);
    }
}
