using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IAssignmentRepository : IEntityRepository<Assignment>
    {
        Task<(IReadOnlyList<Assignment> Items, int Total)> GetPagedWithDetailsByTeamAsync(
            Assignment? filter,
            int pageNumber,
            int pageSize,
            long? teamId);

        Task<IReadOnlyList<Assignment>> GetAssignmentsForMembersInSessionByStatusAsync(
            long sessionId,
            IReadOnlyList<long> memberIds,
            short status);

        Task<IReadOnlyList<Assignment>> GetAssignmentsForMembersInSessionAsync(
            long sessionId,
            IReadOnlyList<long> memberIds);

        Task<bool> IsStaffAssignedToSessionAsync(long sessionId, long staffMemberId);

        Task<IReadOnlyList<Assignment>> GetBySessionIdAsync(long sessionId);

        Task<Assignment?> GetByIdForStaffSuggestionAsync(long assignmentId);

        Task<IReadOnlyList<Assignment>> GetAssignmentsForMembersWithinWindowAsync(
            IReadOnlyList<long> memberIds,
            DateTime windowStart,
            DateTime windowEnd,
            long currentSessionId);

        Task<Assignment?> GetFirstTimeConflictAsync(
            long staffMemberId,
            long currentSessionId,
            DateTime? currentStartAt,
            DateTime? currentEndAt);


        Task<bool> ExistsBySessionAssignedByAndStatusesAsync(
            long sessionId,
            long assignedByMemberId,
            IReadOnlyList<short> statuses);

        Task ReassignAssignedByMemberForTeamAsync(
            long teamId,
            long oldAssignedByMemberId,
            long? newAssignedByMemberId,
            IReadOnlyList<short> statuses);

        Task<List<Assignment>> GetAssignmentsForExportAsync(DateTime? startAt, DateTime? endAt);

        Task<IReadOnlyList<long>> GetStaffMemberIdsBySessionAndRoleAsync(long sessionId, string staffRole);
    }
}
