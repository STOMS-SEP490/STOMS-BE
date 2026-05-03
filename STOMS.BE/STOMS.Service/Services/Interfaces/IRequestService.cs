using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IRequestService : ICrudService<RequestBM>
    {
        Task<RequestBM?> CancelAsync(long id, long memberId, string? reason = null);
        Task<RequestBM?> ApproveAsync(long id, long? approvedByUserId = null);
        Task<RequestBM?> PrepareTeamAssignmentsAsync(long id);
        Task<RequestBM?> RejectAsync(long id, string? reason = null, long? approvedByUserId = null);

        Task<PagedResult<RequestBM>> GetPagedByTeamAsync(
            long teamId,
            int pageNumber,
            int pageSize);

        Task<PagedResult<RequestBM>> GetPagedFilteredAsync(
            RequestFilterBM filter,
            int pageNumber,
            int pageSize);

        Task<RequestApprovalWarningBM?> CheckApprovalWarningsAsync(long id);

        /// <summary>
        /// Xóa Request - chỉ người tạo (ProgramCoordinator) mới được xóa và chỉ khi Request ở trạng thái Pending.
        /// </summary>
        Task<bool> DeleteAsync(long id, long memberId);
    }
}
