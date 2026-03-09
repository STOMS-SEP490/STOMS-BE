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
        var summary = await _dbContext.Users
             .AsNoTracking()
             .GroupBy(x => 1)
             .Select(g => new
             {
                 TotalUsers = g.Count(),
                 ActiveUsers = g.Count(x => x.IsActive),
                 LockedUsers = g.Count(x => !x.IsActive || x.LockedAt != null),
                 ManagerUsers = g.Count(x => x.RoleId == managerRoleId)
             })
             .FirstAsync();

  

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
                TotalUsers: summary.TotalUsers,
                ActiveUsers: summary.ActiveUsers,
                LockedUsers: summary.LockedUsers,
                ManagerUsers: summary.ManagerUsers,
                LoggedInTodayUsers: loggedInTodayUsers);
    }

    public async Task<IReadOnlyList<(long RoleId, string RoleName, int UserCount)>> GetUserRoleDistributionAsync()
    {
        var list = await _dbContext.Users
             .AsNoTracking()
             .GroupBy(u => new { u.RoleId, u.Role.RoleName })
             .Select(g => new
             {
                 g.Key.RoleId,
                 g.Key.RoleName,
                 UserCount = g.Count()
             })
             .OrderBy(x => x.RoleId)
             .ToListAsync();


        return list
            .Select(x => (x.RoleId, x.RoleName, x.UserCount))
            .ToList();
    }
}

