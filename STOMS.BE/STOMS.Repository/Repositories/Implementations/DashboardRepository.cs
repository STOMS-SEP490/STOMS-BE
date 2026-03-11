using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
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

    public async Task<(IReadOnlyList<Assignment> Items, int Total)>
        GetUserTeachingHistoryAssignmentsPagedAsync(
            long memberId,
            string? keyword,
            DateTime? from,
            DateTime? toExclusive,
            short? sessionStatus,
            string? staffRole,
            bool? isOnline,
            int pageNumber,
            int pageSize)
    {
        if (pageNumber <= 0) pageNumber = 1;
        if (pageSize <= 0) pageSize = 10;

        // Teaching history is derived from APPROVED Assignments (Teacher/TA)
        // of the given Member that also have full attendance (check-in & check-out).
        var query = _dbContext.Assignments
            .AsNoTracking()
            .Where(a =>
                a.StaffMemberId != null &&
                a.StaffMemberId == memberId &&
                a.Status == 2) // APPROVED
            .Include(a => a.Session)
                .ThenInclude(s => s.Request)
            .Include(a => a.Session)
                .ThenInclude(s => s.SubjectSession)
            .Include(a => a.Session)
                .ThenInclude(s => s.EventSession)
            .Include(a => a.Session)
                .ThenInclude(s => s.Attendances)
            .Include(a => a.Session)
            .ThenInclude(s => s.Contracts
                .Where(c => c.CreatedByMemberId == memberId))
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim().ToLower();
            query = query.Where(a =>
                (a.Session.SubjectSession != null && a.Session.SubjectSession.Title != null && a.Session.SubjectSession.Title.ToLower().Contains(k)) ||
                (a.Session.EventSession != null && a.Session.EventSession.Title != null && a.Session.EventSession.Title.ToLower().Contains(k)) ||
                (a.Session.Location != null && a.Session.Location.ToLower().Contains(k)));
        }

        if (from.HasValue)
            query = query.Where(a => a.Session.StartAt >= from.Value);

        if (toExclusive.HasValue)
            query = query.Where(a => a.Session.StartAt < toExclusive.Value);

        if (sessionStatus.HasValue && sessionStatus.Value > 0)
            query = query.Where(a => a.Session.Status == sessionStatus.Value);

        if (!string.IsNullOrWhiteSpace(staffRole))
        {
            var sr = staffRole.Trim().ToLower();
            query = query.Where(a => a.StaffRole != null && a.StaffRole.ToLower() == sr);
        }

        if (isOnline.HasValue)
            query = query.Where(a => a.Session.IsOnline == isOnline.Value);

        // Only keep assignments whose member has both CheckinAt and CheckoutAt.
        query = query.Where(a =>
            a.Session.Attendances.Any(att =>
                att.MemberId == memberId &&
                att.CheckinAt != null &&
                att.CheckoutAt != null));

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(a => a.Session.StartAt)
            .ThenByDescending(a => a.SessionId)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task<IReadOnlyList<(
      long SessionId,
      DateTime StartAt,
      DateTime EndAt,
      short SessionStatus,
      bool HasCompletedAttendance,
      decimal ContractAmount
  )>> GetUserWorkloadSessionsAsync(
      long memberId,
      DateTime startAtInclusive,
      DateTime endAtExclusive)
    {
        var rows = await _dbContext.Assignments
            .AsNoTracking()
            .Where(a =>
                a.StaffMemberId == memberId &&
                a.Status == 2 &&
                a.Session.StartAt >= startAtInclusive &&
                a.Session.StartAt < endAtExclusive)
            .GroupBy(a => a.SessionId)
            .Select(g => new
            {
                SessionId = g.Key,

                StartAt = g.First().Session.StartAt,
                EndAt = g.First().Session.EndAt,
                SessionStatus = g.First().Session.Status,

                HasCompletedAttendance = g.First().Session.Attendances
                    .Any(att =>
                        att.MemberId == memberId &&
                        att.CheckinAt != null &&
                        att.CheckoutAt != null),

                ContractAmount = g.First().Session.Contracts
                    .Where(c => c.CreatedByMemberId == memberId && c.Amount != null)
                    .Sum(c => (double)c.Amount!.Value)
            })
            .ToListAsync();

        return rows.Select(x => (
            x.SessionId,
            x.StartAt,
            x.EndAt,
            x.SessionStatus,
            x.HasCompletedAttendance,
            x.ContractAmount
        )).ToList();
    }
    public async Task<(List<Attendance> Items, int Total)> GetUserAttendanceHistoryPagedAsync(
    long memberId,
    string? keyword,
    DateTime? from,
    DateTime? toExclusive,
    bool? missingCheckin,
    bool? missingCheckout,
    int pageNumber,
    int pageSize)
    {
        var query = _dbContext.Attendances
            .AsNoTracking()
            .Where(x => x.MemberId == memberId)
            .Include(x => x.Session)
                .ThenInclude(s => s.SubjectSession)
            .Include(x => x.Session)
                .ThenInclude(s => s.EventSession)
            .Include(x => x.Session)
                .ThenInclude(s => s.Request)
            .Include(x => x.AttendanceByMember)
                .ThenInclude(m => m.User)
            .Include(x => x.AttendanceByMember)
                .ThenInclude(m => m.Team)
            .AsQueryable();

        // Filter keyword (tìm theo tên phiên)
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();

            query = query.Where(x =>
                (x.Session.SubjectSession != null &&
                 x.Session.SubjectSession.Title.ToLower().Contains(kw)) ||

                (x.Session.EventSession != null &&
                 x.Session.EventSession.Title.ToLower().Contains(kw))
            );
        }

        // Filter ngày
        if (from.HasValue)
        {
            query = query.Where(x => x.CheckinAt >= from.Value);
        }

        if (toExclusive.HasValue)
        {
            query = query.Where(x => x.CheckoutAt < toExclusive.Value);
        }

        // Filter thiếu checkin
        if (missingCheckin == true)
        {
            query = query.Where(x => x.CheckinAt == null);
        }

        // Filter thiếu checkout
        if (missingCheckout == true)
        {
            query = query.Where(x => x.CheckoutAt == null);
        }

        var total = await query.CountAsync();

        if (pageNumber <= 0)
            pageNumber = 1;

        if (pageSize <= 0)
            pageSize = 10;

        var skip = (pageNumber - 1) * pageSize;

        var items = await query
            .OrderByDescending(x => x.Session.StartAt)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }
}

