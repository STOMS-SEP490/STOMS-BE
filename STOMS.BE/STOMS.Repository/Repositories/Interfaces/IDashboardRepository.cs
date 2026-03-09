namespace STOMS.Repository.Repositories.Interfaces;

public interface IDashboardRepository
{
    Task<(int TotalUsers, int ActiveUsers, int LockedUsers, int ManagerUsers, int LoggedInTodayUsers)>
        GetUsersSummaryAsync(DateTime dayStart, DateTime dayEndExclusive, long managerRoleId);

    Task<IReadOnlyList<(long RoleId, string RoleName, int UserCount)>> GetUserRoleDistributionAsync();
}

