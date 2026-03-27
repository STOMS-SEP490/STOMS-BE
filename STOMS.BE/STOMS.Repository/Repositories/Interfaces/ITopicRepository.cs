using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ITopicRepository : IEntityRepository<Topic>
    {
        Task<Topic?> GetByIdWithDetailIncludesAsync(long id);
        Task<(IReadOnlyList<Topic> Items, int Total)> GetPagedBasicAsync(
            Topic? filter,
            bool? isActiveFilter,
            int pageNumber,
            int pageSize);
        Task<bool> IsTopicNameExistsAsync(string topicName, long? excludeId = null);
    }
}
