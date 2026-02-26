using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IEventService : ICrudService<EventBM>
    {
        Task<EventBM> DeactivateAsync(long id);
        Task<EventBM> ActivateAsync(long id);
    }
}
