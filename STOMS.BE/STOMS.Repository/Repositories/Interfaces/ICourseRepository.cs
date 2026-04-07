using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ICourseRepository : IEntityRepository<Course>
    {
        Task<bool> IsCourseCodeDuplicateAsync(string courseCode, long? excludeId = null);
        Task<(IReadOnlyList<Course> Items, int Total)> GetPagedWithDetailsAsync(
          Course? filter,
          bool? isActiveFilter,
          int pageNumber,
          int pageSize);
    }
}
