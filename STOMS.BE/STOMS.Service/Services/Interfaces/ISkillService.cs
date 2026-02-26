using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ISkillService : ICrudService<SkillBM>
    {
        Task<SkillBM?> ActivateAsync(long id);
        Task<SkillBM?> DeactivateAsync(long id);
    }
}
