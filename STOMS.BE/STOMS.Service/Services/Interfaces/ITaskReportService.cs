using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System.Collections.Generic;
using System;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ITaskReportService : ICrudService<TaskReportBM>
    {
        Task<TaskReportBM> SubmitTaskReportAsync(
            long memberId,
            long? requestId,
            long? sessionId,
            string title,
            string description,
            DateTime? startAt,
            DateTime? endAt,
            IReadOnlyList<ExpenseSubmitItemBM>? expenses);

        Task<bool> DeleteTaskReportForOwnerAsync(
            long taskReportId,
            long memberId);
        Task<TaskReportBM?> UpdateAsync( long taskReportId, TaskReportBM model, long memberId);

        Task<PagedResult<TaskReportBM>> GetPagedFilteredAsync(
        TaskReportBM filter,
        int pageNumber,
        int pageSize);
    }
}
