using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ITopicService : ICrudService<TopicBM>
    {
        Task<TopicBM?> ActivateAsync(long id);
        Task<TopicBM?> DeactivateAsync(long id);
    }
}
