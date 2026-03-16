using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using System.Linq;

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
      short AssignmentStatus,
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
                a.Session.StartAt >= startAtInclusive &&
                a.Session.StartAt < endAtExclusive)
            .GroupBy(a => a.SessionId)
            .Select(g => new
            {
                SessionId = g.Key,

                StartAt = g.First().Session.StartAt,
                EndAt = g.First().Session.EndAt,
                SessionStatus = g.First().Session.Status,
                AssignmentStatus = g.First().Status,

                HasCompletedAttendance = g.First().Session.Attendances
                    .Any(att =>
                        att.MemberId == memberId &&
                        att.CheckinAt != null &&
                        att.CheckoutAt != null),

                ContractAmount = g.First().Session.Contracts
                    .Where(c => c.CreatedByMemberId == memberId && c.Amount != null && c.IsPaid == true)
                    .Sum(c => c.Amount!.Value)
            })
            .ToListAsync();

        return rows.Select(x => (
            x.SessionId,
            x.StartAt,
            x.EndAt,
            x.SessionStatus,
            x.AssignmentStatus,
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

    public async Task<List<(
    long TeamId,
    string TeamName,
    int TotalMembers,
    int ActiveMembers,
    int TotalSessions,
    int CompletedSessions,
    int CanceledSessions,
    int UpcomingSessions,
    double TotalTeachingHours
)>> GetTeamStatisticsRawAsync(
    long? teamId,
    string? keyword,
    DateTime? from,
    DateTime? toExclusive)
    {
        var query = _dbContext.Teams
            .Include(x => x.TeamTopics)
            .ThenInclude(x => x.Topic)
            .AsNoTracking()
            .AsQueryable();

                if (teamId.HasValue)
                    query = query.Where(x => x.TeamId == teamId.Value);

                if (!string.IsNullOrWhiteSpace(keyword))
                {
                    keyword = keyword.Trim();

                    query = query.Where(team =>
                        team.TeamName.ToLower().Contains(keyword.ToLower()) ||
                        team.TeamTopics.Any(tt => tt.Topic.TopicName.ToLower().Contains(keyword.ToLower()))
            );
        }

        var teams = await query
            .Select(x => new { x.TeamId, x.TeamName })
            .ToListAsync();

        var result = new List<(
            long,
            string,
            int,
            int,
            int,
            int,
            int,
            int,
            double)>();

        foreach (var team in teams)
        {
            var totalMembers = await _dbContext.Members
                .CountAsync(x => x.TeamId == team.TeamId);

            var activeMembers = await _dbContext.Members
                .CountAsync(x =>
                    x.TeamId == team.TeamId &&
                    x.User.IsActive == true);

            var sessionsQuery = _dbContext.Assignments
                .Where(a =>
                    a.Status == 2 &&
                    a.StaffMember.TeamId == team.TeamId)
                .Select(a => a.Session)
                .Where(s => s != null)
                .Distinct();

            if (from.HasValue)
                sessionsQuery = sessionsQuery.Where(x => x.StartAt >= from.Value);

            if (toExclusive.HasValue)
                sessionsQuery = sessionsQuery.Where(x => x.StartAt < toExclusive.Value);

            var sessions = await sessionsQuery.ToListAsync();

            var completed = sessions
                .Where(x => x.Status == 9)
                .ToList();

            var canceled = sessions.Count(x => x.Status == 7);

            var upcoming = sessions.Count(x => x.Status == 6 || x.Status == 8);

            var teachingHours = completed.Sum(x =>
            {
                var duration = x.EndAt - x.StartAt;
                return duration.TotalHours < 0 ? 0 : duration.TotalHours;
            });

            result.Add((
                team.TeamId,
                team.TeamName,
                totalMembers,
                activeMembers,
                sessions.Count,
                completed.Count,
                canceled,
                upcoming,
                teachingHours
            ));
        }

        return result;
    }

    public async Task<List<(long TopicId, string TopicName, int TeamCount)>>
    GetTopicDistributionRawAsync()
    {
        var result = await _dbContext.TeamTopics
            .AsNoTracking()
            .GroupBy(x => new { x.TopicId, x.Topic.TopicName })
            .Select(g => new
            {
                TopicId = g.Key.TopicId,
                TopicName = g.Key.TopicName,
                TeamCount = g.Select(x => x.TeamId).Distinct().Count()
            })
            .OrderByDescending(x => x.TeamCount)
            .ToListAsync();

        return result
            .Select(x => (
                x.TopicId,
                x.TopicName,
                x.TeamCount
            ))
            .ToList();
    }

    public async Task<(int TotalEquipment, int Available,  int Borrowed, int Damaged, int Lost, int Unavailable)> GetEquipmentStatisticsRawAsync()
    {
        var equipments = await _dbContext.Equipment
            .AsNoTracking()
            .ToListAsync();

        var total = equipments.Count;

        var available = equipments.Count(x => x.Status == 1);
        var borrowed = equipments.Count(x => x.Status == 2);
        var damaged = equipments.Count(x => x.Status == 3);
        var lost = equipments.Count(x => x.Status == 4);
        var unavailable = equipments.Count(x => x.Status == 5);

        return (
            TotalEquipment: total,
            Available: available,
            Borrowed: borrowed,
            Damaged: damaged,
            Lost: lost,
            Unavailable: unavailable
        );
    }

    public async Task<List<(long CategoryId, string CategoryName, int TotalEquipment)>>GetEquipmentCategoryDistributionRawAsync()
    {
        return await _dbContext.Equipment
            .AsNoTracking()
            .GroupBy(x => new { x.CategoryId, x.Category.CategoryName })
            .Select(g => new ValueTuple<long, string, int>(
                g.Key.CategoryId,
                g.Key.CategoryName,
                g.Count()
            ))
            .ToListAsync();
    }

    public async Task<(int TotalCourses, int ActiveCourses, int TotalSubjects, int TotalSubjectSessions)>GetCourseSummaryRawAsync()
    {
        var courseStats = await _dbContext.Courses
            .AsNoTracking()
            .GroupBy(x => 1)
            .Select(g => new
            {
                TotalCourses = g.Count(),
                ActiveCourses = g.Count(x => x.IsActive)
            })
            .FirstOrDefaultAsync();

        var subjectStats = await _dbContext.Subjects
            .GroupBy(x => 1)
            .Select(g => new
            {
                TotalSubjects = g.Count(),
                TotalSubjectSessions = g.Sum(s => s.SubjectSessions.Count)
            })
            .FirstOrDefaultAsync();

        return (
            courseStats?.TotalCourses ?? 0,
            courseStats?.ActiveCourses ?? 0,
            subjectStats?.TotalSubjects ?? 0,
            subjectStats?.TotalSubjectSessions ?? 0
        );
    }

    public async Task<List<(long TopicId, string TopicName, int TotalSubjects)>>GetSubjectTopicDistributionRawAsync()
    {
        return await _dbContext.Subjects
            .AsNoTracking()
            .Where(x => x.TopicId != null)
            .GroupBy(x => new { x.TopicId, x.Topic.TopicName })
            .Select(g => new ValueTuple<long, string, int>(
                g.Key.TopicId.Value,
                g.Key.TopicName,
                g.Count()
            ))
            .ToListAsync();
    }
    public async Task<List<int>> GetSessionCountPerSubjectAsync()
    {
        return await _dbContext.Subjects
            .AsNoTracking()
            .Select(x => x.SubjectSessions.Count)
            .ToListAsync();
    }

    public async Task<List<(long CourseId, string CourseName, string CourseCode, int TotalEnrollments)>>GetPopularCoursesRawAsync()
    {
        var grouped = await _dbContext.Requests
            .Where(r =>
                r.CourseId != null &&
                r.Status == 6)
            .GroupBy(r => r.CourseId)
            .Select(g => new
            {
                CourseId = g.Key.Value,
                TotalEnrollments = g.Count()
            })
            .OrderByDescending(x => x.TotalEnrollments)
            .ToListAsync();

        var courseIds = grouped.Select(x => x.CourseId).ToList();

        var courses = await _dbContext.Courses
            .Where(c => courseIds.Contains(c.CourseId))
            .Select(c => new
            {
                c.CourseId,
                c.CourseName,
                c.CourseCode
            })
            .ToListAsync();

        var result = grouped
            .Join(
                courses,
                g => g.CourseId,
                c => c.CourseId,
                (g, c) => new ValueTuple<long, string, string, int>(
                    c.CourseId,
                    c.CourseName,
                    c.CourseCode,
                    g.TotalEnrollments
                )
            )
            .OrderByDescending(x => x.Item4)
            .ToList();

        return result;
    }

    public async Task<(int TotalEvents, int ActiveEvents, int TotalSessions, int UpcomingEvents)>GetEventSummaryAsync()
    {
        var eventStats = await _dbContext.Events
            .AsNoTracking()
            .GroupBy(x => 1)
            .Select(g => new
            {
                TotalEvents = g.Count(),
                ActiveEvents = g.Count(x => x.IsActive)
            })
            .FirstOrDefaultAsync();

        var totalSessions = await _dbContext.EventSessions
            .AsNoTracking()
            .CountAsync();

        var upcomingEvents = await _dbContext.Requests
            .AsNoTracking()
            .Where(r => r.EventId != null && r.Status == 5)
            .Select(r => r.EventId)
            .Distinct()
            .CountAsync();

        return (
            eventStats?.TotalEvents ?? 0,
            eventStats?.ActiveEvents ?? 0,
            totalSessions,
            upcomingEvents
        );
    }

    public async Task<List<(string Status, int TotalEvents)>> GetEventStatusDistributionRawAsync()
    {
        var eventStats = await _dbContext.Events
            .AsNoTracking()
            .GroupBy(x => 1)
            .Select(g => new
            {
                ActiveEvents = g.Count(x => x.IsActive),
                InactiveEvents = g.Count(x => !x.IsActive)
            })
            .FirstOrDefaultAsync();

        var requestStats = await _dbContext.Requests
            .AsNoTracking()
            .Where(r => r.EventId != null)
            .GroupBy(x => 1)
            .Select(g => new
            {
                CompletedEvents = g
                    .Where(r => r.Status == 6)
                    .Select(r => r.EventId)
                    .Distinct()
                    .Count(),

                CancelledEvents = g
                    .Where(r => r.Status == 7)
                    .Select(r => r.EventId)
                    .Distinct()
                    .Count()
            })
            .FirstOrDefaultAsync();

        return new List<(string Status, int TotalEvents)>
    {
        ("Active", eventStats?.ActiveEvents ?? 0),
        ("Inactive", eventStats?.InactiveEvents ?? 0),
        ("Completed", requestStats?.CompletedEvents ?? 0),
        ("Cancelled", requestStats?.CancelledEvents ?? 0)
    };
    }
    public async Task<List<int>> GetSessionCountPerEventAsync()
    {
        return await _dbContext.Events
            .AsNoTracking()
            .Select(x => x.EventSessions.Count)
            .ToListAsync();
    }

    public async Task<(List<Request> Requests, int TotalItems)> GetUpcomingEventRequestsAsync(
    string? keyword,
    DateOnly currentDate,
    DateOnly? fromDate,
    DateOnly? toDate,
    int pageNumber,
    int pageSize)
    {
        var query = _dbContext.Requests
            .AsNoTracking()
            .Include(x => x.Event)
            .ThenInclude(x => x.EventSessions)
            .Where(x =>
                x.EventId != null &&
                x.StartDate >= currentDate);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(x =>
                x.RequestName.ToLower().Contains(keyword.ToLower()) ||
                x.RequestCode.ToLower().Contains(keyword.ToLower()) ||
                x.Event.EventName.ToLower().Contains(keyword.ToLower()));
        }

        if (fromDate.HasValue)
        {
            query = query.Where(x => x.StartDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(x => x.StartDate <= toDate.Value);
        }

        var totalItems = await query.CountAsync();

        var requests = await query
            .OrderBy(x => x.StartDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (requests, totalItems);
    }


    public async Task<(int TotalContracts, int PaidContracts, int UnpaidContracts)> GetContractSummaryAsync()
    {
        var data = await _dbContext.Contracts
            .GroupBy(x => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Paid = g.Count(x => x.IsPaid == true),
                Unpaid = g.Count(x => x.IsPaid == false || x.IsPaid == null)
            })
            .FirstOrDefaultAsync();

        return (data?.Total ?? 0, data?.Paid ?? 0, data?.Unpaid ?? 0);
    }

    public async Task<(decimal TotalValue, decimal HighestValue, decimal LowestValue, int TotalContracts)>
    GetContractValueStatisticsAsync()
    {
        var data = await _dbContext.Contracts
            .Where(x => x.Amount != null && x.IsPaid == true)
            .GroupBy(x => 1)
            .Select(g => new
            {
                TotalValue = g.Sum(x => x.Amount!.Value),
                HighestValue = g.Max(x => x.Amount!.Value),
                LowestValue = g.Min(x => x.Amount!.Value),
                TotalContracts = g.Count()
            })
            .FirstOrDefaultAsync();

        return (
            data?.TotalValue ?? 0,
            data?.HighestValue ?? 0,
            data?.LowestValue ?? 0,
            data?.TotalContracts ?? 0
        );
    }

    public async Task<(int totalContracts,
                   int paidContracts,
                   int unpaidContracts,
                   decimal paidValue,
                   decimal unpaidValue)> GetMemberContractSummaryAsync(long memberId)
    {
        var result = await _dbContext.Contracts
            .Where(x => x.CreatedByMemberId == memberId)
            .GroupBy(x => 1)
            .Select(g => new
            {
                totalContracts = g.Count(),
                paidContracts = g.Count(x => x.IsPaid == true),
                unpaidContracts = g.Count(x => x.IsPaid != true),
                paidValue = g.Where(x => x.IsPaid == true).Sum(x => x.Amount ?? 0),
                unpaidValue = g.Where(x => x.IsPaid != true).Sum(x => x.Amount ?? 0)
            })
            .FirstOrDefaultAsync();

        return (
            result?.totalContracts ?? 0,
            result?.paidContracts ?? 0,
            result?.unpaidContracts ?? 0,
            result?.paidValue ?? 0,
            result?.unpaidValue ?? 0
        );
    }

    public async Task<(List<Contract> Items, int TotalItems)>GetMemberContractsAsync(
    long memberId,
    string? keyword,
    DateTime? fromDate,
    DateTime? toDate,
    int pageNumber,
    int pageSize)
    {
        var query = _dbContext.Contracts
            .Include(x => x.Session)
                .ThenInclude(s => s.SubjectSession)
            .Include(x => x.Session)
                .ThenInclude(s => s.EventSession)
            .Where(x => x.CreatedByMemberId == memberId);

        if (!string.IsNullOrWhiteSpace(keyword))
            query = query.Where(x => x.ContractCode.Contains(keyword));

        if (fromDate.HasValue)
            query = query.Where(x => x.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(x => x.CreatedAt <= toDate.Value);

        var totalItems = await query.CountAsync();

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalItems);
    }

    public async Task<(int TotalSkills, int ActiveSkills, int MembersWithSkill, int TotalMemberSkills)>GetSkillStatisticsSummaryAsync()
    {
        var totalSkills = await _dbContext.Skills.CountAsync();

        var activeSkills = await _dbContext.Skills
            .Where(x => x.IsActive)
            .CountAsync();

        var totalMemberSkills = await _dbContext.MemberSkills
            .Where(x => x.IsActive)
            .CountAsync();

        var membersWithSkill = await _dbContext.MemberSkills
            .Where(x => x.IsActive)
            .Select(x => x.MemberId)
            .Distinct()
            .CountAsync();

        return (totalSkills, activeSkills, membersWithSkill, totalMemberSkills);
    }


    public async Task<List<(long SkillId, string SkillName, int MemberCount)>> GetSkillDistributionAsync()
    {
        var result = await _dbContext.MemberSkills
            .AsNoTracking()
            .GroupBy(x => new { x.SkillId, x.Skill.SkillName })
            .Select(g => new
            {
                SkillId = g.Key.SkillId,
                SkillName = g.Key.SkillName,
                MemberCount = g.Count()
            })
            .OrderByDescending(x => x.MemberCount)
            .ToListAsync();

        return result
            .Select(x => (x.SkillId, x.SkillName, x.MemberCount))
            .ToList();
    }

    public async Task<List<Wallet>> GetWalletsWithTransactionsAsync(long? walletId)
    {
        var query = _dbContext.Wallets
            .Include(w => w.Transactions)
                .ThenInclude(t => t.Contributions)
            .Include(w => w.Transactions)
                .ThenInclude(t => t.Expenses)
            .AsQueryable();

        if (walletId.HasValue)
        {
            query = query.Where(w => w.WalletId == walletId.Value);
        }

        return await query.ToListAsync();
    }

    public async Task<List<Transaction>> GetWalletTransactionsAsync( long? walletId, DateTime start, DateTime end)
    {
        var query = _dbContext.Transactions
            .Where(t =>
                t.TransactionDate >= start &&
                t.TransactionDate < end);

        if (walletId.HasValue)
        {
            query = query.Where(t => t.WalletId == walletId.Value);
        }

        return await query.ToListAsync();
    }

    public async Task<(decimal TotalContribution, decimal TotalExpense)>GetWalletMetricsAsync(long? walletId, DateTime start, DateTime end)
    {
        var query = _dbContext.Transactions
            .Where(t =>
                t.TransactionDate >= start &&
                t.TransactionDate < end);

        if (walletId.HasValue)
        {
            query = query.Where(t => t.WalletId == walletId.Value);
        }

        var totalContribution = await query
            .Where(t => t.Transactiontype == 2)
            .SumAsync(t => t.Amount);

        var totalExpense = await query
            .Where(t => t.Transactiontype == 1)
            .SumAsync(t => t.Amount);

        return (totalContribution, totalExpense);
    }

    public async Task<List<Transaction>> GetContributionTransactionsAsync(
    long? walletId,
    DateTime from,
    DateTime to)
    {
        var query = _dbContext.Transactions
            .Include(t => t.CreatedByNavigation)
                .ThenInclude(m => m.User)
            .Include(t => t.CreatedByNavigation)
                .ThenInclude(m => m.Team)
            .Include(t => t.Wallet)
            .Where(t =>
                t.Transactiontype == 2 &&
                t.TransactionDate >= from &&
                t.TransactionDate < to);

        if (walletId.HasValue)
            query = query.Where(t => t.WalletId == walletId.Value);

        return await query.ToListAsync();
    }

    public async Task<(int TotalRequests,
                    int PendingRequests,
                    int RejectedRequests,
                    int ApprovedRequests,
                    int AssigningRequests,
                    int PublishedRequests,
                    int CompletedRequests,
                    int CancelledRequests)>
 GetRequestSummaryAsync(DateTime from, DateTime to)
    {
        var query = _dbContext.Requests
            .Where(x => x.CreatedAt >= from && x.CreatedAt < to);

        var data = await query
            .GroupBy(x => 1)
            .Select(g => new
            {
                TotalRequests = g.Count(),

                PendingRequests = g.Count(x => x.Status == 1),

                RejectedRequests = g.Count(x => x.Status == 2),

                ApprovedRequests = g.Count(x => x.Status == 3),

                AssigningRequests = g.Count(x => x.Status == 4),

                PublishedRequests = g.Count(x => x.Status == 5),

                CompletedRequests = g.Count(x => x.Status == 6),

                CancelledRequests = g.Count(x => x.Status == 7)
            })
            .FirstOrDefaultAsync();

        return (
            data?.TotalRequests ?? 0,
            data?.PendingRequests ?? 0,
            data?.RejectedRequests ?? 0,
            data?.ApprovedRequests ?? 0,
            data?.AssigningRequests ?? 0,
            data?.PublishedRequests ?? 0,
            data?.CompletedRequests ?? 0,
            data?.CancelledRequests ?? 0
        );
    }

    public async Task<(int TotalSessions,
                   int PendingSessions,
                   int ApprovedSessions,
                   int RejectedSessions,
                   int AssigningSessions,
                   int AssignmentRejectedSessions,
                   int AssignedSessions,
                   int CancelledSessions,
                   int OngoingSessions,
                   int CompletedSessions)>GetSessionSummaryAsync(DateTime? fromDate, DateTime? toDate)
    {
        var query = _dbContext.Sessions.AsQueryable();

        if (fromDate.HasValue)
            query = query.Where(x => x.StartAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(x => x.StartAt <= toDate.Value);

        var data = await query
            .GroupBy(x => 1)
            .Select(g => new
            {
                TotalSessions = g.Count(),

                PendingSessions = g.Count(x => x.Status == 1),
                ApprovedSessions = g.Count(x => x.Status == 2),
                RejectedSessions = g.Count(x => x.Status == 3),
                AssigningSessions = g.Count(x => x.Status == 4),
                AssignmentRejectedSessions = g.Count(x => x.Status == 5),
                AssignedSessions = g.Count(x => x.Status == 6),
                CancelledSessions = g.Count(x => x.Status == 7),
                OngoingSessions = g.Count(x => x.Status == 8),
                CompletedSessions = g.Count(x => x.Status == 9)
            })
            .FirstOrDefaultAsync();

        return (
            data?.TotalSessions ?? 0,
            data?.PendingSessions ?? 0,
            data?.ApprovedSessions ?? 0,
            data?.RejectedSessions ?? 0,
            data?.AssigningSessions ?? 0,
            data?.AssignmentRejectedSessions ?? 0,
            data?.AssignedSessions ?? 0,
            data?.CancelledSessions ?? 0,
            data?.OngoingSessions ?? 0,
            data?.CompletedSessions ?? 0
        );
    }
}

