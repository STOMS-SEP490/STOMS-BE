using STOMS.Repository.Models;

namespace STOMS.Repository.Repositories.Interfaces;

public interface IDashboardRepository
{
    Task<(int TotalUsers, int ActiveUsers, int LockedUsers, int ManagerUsers, int LoggedInTodayUsers)>
        GetUsersSummaryAsync(DateTime dayStart, DateTime dayEndExclusive, long managerRoleId);

    Task<IReadOnlyList<(long RoleId, string RoleName, int UserCount)>> GetUserRoleDistributionAsync();

    Task<(IReadOnlyList<Assignment> Items, int Total)>
       GetUserTeachingHistoryAssignmentsPagedAsync(
           long memberId,
           string? keyword,
           DateTime? from,
           DateTime? toExclusive,
           short? sessionStatus,
           string? staffRole,
           bool? isOnline,
           int pageNumber,
           int pageSize);

    Task<IReadOnlyList<(
      long SessionId,
      DateTime StartAt,
      DateTime EndAt,
      short SessionStatus,
      bool HasCompletedAttendance,
      decimal ContractAmount
  )>> GetUserWorkloadSessionsAsync(
      long memberId,
      DateTime startAtInclusive,
      DateTime endAtExclusive);

    Task<(List<Attendance> Items, int Total)> GetUserAttendanceHistoryPagedAsync(
    long memberId,
    string? keyword,
    DateTime? from,
    DateTime? toExclusive,
    bool? missingCheckin,
    bool? missingCheckout,
    int pageNumber,
    int pageSize);
}

