using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ITaskReportRepository : IEntityRepository<TaskReport>
    {
        Task<(IReadOnlyList<TaskReport> Items, int Total)>
        GetPagedWithDetailsAsync(
    TaskReport? filter,
    DateTime? star,
    DateTime? end,
    int pageNumber,
    int pageSize);

        Task<List<TaskReport>> GetTaskReportsForExportAsync(DateTime? startAt, DateTime? endAt);
    }
}
