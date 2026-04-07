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
        Task<SkillBM?> ActivateAsync(long id, long memberId);
        Task<SkillBM?> DeactivateAsync(long id, long memberId);
        Task<SkillBM> CreateAsync(SkillBM model, long memberId);
        Task<SkillBM> UpdateAsync(long id, SkillBM model, long memberId);
        Task<bool> DeleteAsync(long skillId, long memberId);
    }
}
