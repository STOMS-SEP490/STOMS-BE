using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ISubjectRepository : IEntityRepository<Subject>
    {
        Task<bool> ExistsByTopicIdAsync(long topicId);
        Task<int> DeactivateAllByTopicIdAsync(long topicId);
        Task<bool> IsSubjectCodeExistsAsync(string subjectCode, long? excludeId = null);
        Task<(IReadOnlyList<Subject> Items, int Total)> GetPagedWithDetailsAsync(
          Subject? filter,
          bool? isActiveFilter,
          int pageNumber,
          int pageSize);
    }
}
