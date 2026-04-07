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
        Task<PagedResult<TopicBM>> GetPagedFilteredWithIsActiveAsync(
            TopicBM filter,
            bool? isActive,
            int pageNumber,
            int pageSize);
        Task<TopicDetailBM?> GetDetailAsync(long id, bool isManager);
        Task<TopicBM?> ActivateAsync(long id, long userId);
        Task<TopicBM?> DeactivateAsync(long id,long userId);
        Task<TopicBM> CreateAsync(TopicBM model, long userId);
        Task<TopicBM?> UpdateAsync(long id, TopicBM model, long userId);
        Task<bool> DeleteAsync(long id, long userId);
    }
}
