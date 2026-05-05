using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IRequestRepository : IEntityRepository<Request>
    {
        Task<Request?> GetForUpdateAsync(long id);

        Task<Request?> GetForApprovalAsync(long id);

        Task<Request?> GetForRejectAsync(long id);

        Task<bool> ExistsCodeAsync(string code);

        Task<int> CountByCodePrefixAsync(string prefix);
        Task<bool> ExistsByEventIdAsync(long eventId);
        Task<bool> ExistsByCourseIdAsync(long courseId);
        Task<bool> ExistsBySubjectIdAsync(long subjectId);
        Task<bool> HasAnySessionByEventIdAsync(long eventId);
        Task<bool> HasAnySessionByCourseIdAsync(long courseId);
        Task<bool> HasAnySessionBySubjectIdAsync(long subjectId);

        Task<(IReadOnlyList<Request> Items, int Total)> GetPagedByTeamAsync(
            long teamId,
            int pageNumber,
            int pageSize);

        Task<(IReadOnlyList<Request> Items, int Total)> GetPagedWithDetailsAsync(
            Request? filter,
            bool? isCourseOrSubjectRequest,
            IReadOnlyList<short>? statuses,
            IReadOnlyList<short>? sessionStatuses,
            IReadOnlyList<short>? assignmentStatuses,
            long? teamId,
            long? participatingMemberId,
            bool? isMissingTaskReportForSessionsByMember,
            long? missingTaskReportMemberId,
            bool? isAssignmentApprovalNeeded,
            bool? isNeedingStaffAssignment,
            long? assignedByMemberIdForFilter,
            DateOnly? startAt,
            DateOnly? endAt,
            int pageNumber,
            int pageSize,
            IReadOnlyList<int>? requestTypes = null);
        Task<bool> IsCourseInUseAsync(long courseId);
        Task<bool> IsEventInUseAsync(long eventId);
        Task<bool> IsSubjectInUseAsync(long subjectId);
        Task<bool> IsEventSessionInUseAsync(long eventSessionId);

        Task<Request?> GetByIdWithSessionsAsync(long requestId);

        Task<List<Request>> GetRequestsForExportAsync(DateTime? startAt, DateTime? endAt);

    }
}
