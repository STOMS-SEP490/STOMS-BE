using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Repositories.Interfaces;

namespace STOMS.Repository.Repositories.Implementations;

public class DashboardRepository : IDashboardRepository
{
    private readonly STOMSContext _dbContext;

    public DashboardRepository(STOMSContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(int TotalUsers, int ActiveUsers, int LockedUsers, int ManagerUsers, int LoggedInTodayUsers)>
     GetUsersSummaryAsync(DateTime dayStart, DateTime dayEndExclusive, long managerRoleId)
    {
        var users = _dbContext.Users.AsNoTracking();

        var totalUsers = await users.CountAsync();

        var activeUsers = await users.CountAsync(u => u.IsActive);

        var lockedUsers = await users.CountAsync(u => !u.IsActive || u.LockedAt != null);

        var managerUsers = await users.CountAsync(u => u.RoleId == managerRoleId);

        var loggedInTodayUsers = await _dbContext.AuthSessions
            .AsNoTracking()
            .Where(s => s.RevokedAt == null)
            .Where(s =>
                (s.LastUsedAt != null && s.LastUsedAt >= dayStart && s.LastUsedAt < dayEndExclusive) ||
                (s.LastUsedAt == null && s.CreatedAt != null && s.CreatedAt >= dayStart && s.CreatedAt < dayEndExclusive))
            .Select(s => s.UserId)
            .Distinct()
            .CountAsync();

        return (
            TotalUsers: totalUsers,
            ActiveUsers: activeUsers,
            LockedUsers: lockedUsers,
            ManagerUsers: managerUsers,
            LoggedInTodayUsers: loggedInTodayUsers);
    }
}

