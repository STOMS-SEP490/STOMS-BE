using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IAssignmentService : ICrudService<AssignmentBM>
    {
        Task<IReadOnlyList<AssignmentBM>> AssignMembersAsync(
            IReadOnlyList<AssignMemberItemBM> items,
            long currentMemberId);

        Task<IReadOnlyList<SuggestedStaffBM>?> SuggestStaffAsync(
            long assignmentId,
            long currentMemberId);

        Task<IReadOnlyList<AssignmentBM>> ApproveAssignmentsAsync(
            IReadOnlyList<long> assignmentIds,
            long approvedByMemberId);

        Task<AssignmentBM> RejectAssignmentAsync(
           long assignmentId,
           string reason, long approvedByMemberId);

        Task<AssignmentBM> MarkBusyAsync(
            long assignmentId,
            long staffMemberId,
            string reason);
    }
}
