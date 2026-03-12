using AutoMapper;
using CloudinaryDotNet.Core;
using STOMS.Repository.Models;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;

namespace STOMS.Service.Services.Implementations;

public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    public DashboardService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<DashboardUsersSummaryBM> GetUsersSummaryAsync()
    {
        // NOTE: codebase currently uses roleId == 1 as "Manager" (see SessionController).
        const long managerRoleId = 1;

        var todayStart = VietnamTimeHelper.Now().Date;
        var tomorrowStart = todayStart.AddDays(1);

        var data = await _unitOfWork.DashboardRepository
            .GetUsersSummaryAsync(todayStart, tomorrowStart, managerRoleId);

        return new DashboardUsersSummaryBM
        {
            Date = todayStart,
            TotalUsers = data.TotalUsers,
            ActiveUsers = data.ActiveUsers,
            LockedUsers = data.LockedUsers,
            ManagerUsers = data.ManagerUsers,
            LoggedInTodayUsers = data.LoggedInTodayUsers
        };
    }

    public async Task<IReadOnlyList<DashboardUserRoleDistributionBM>> GetUserRoleDistributionAsync()
    {
        var raw = await _unitOfWork.DashboardRepository.GetUserRoleDistributionAsync();

        var total = raw.Sum(x => (long)x.UserCount);
        if (total == 0)
        {
            return raw
                .Select(x => new DashboardUserRoleDistributionBM
                {
                    RoleId = x.RoleId,
                    RoleName = x.RoleName,
                    UserCount = x.UserCount,
                    Percentage = 0
                })
                .ToList();
        }

        return raw
            .Select(x => new DashboardUserRoleDistributionBM
            {
                RoleId = x.RoleId,
                RoleName = x.RoleName,
                UserCount = x.UserCount,
                Percentage = Math.Round((double)x.UserCount * 100.0 / total, 1)
            })
            .ToList();
    }

    public async Task<DashboardUsersOverviewBM> GetUsersOverviewAsync()
    {
        var summary = await GetUsersSummaryAsync();

        var roles = await GetUserRoleDistributionAsync();

        return new DashboardUsersOverviewBM
        {
            Summary = summary,
            RoleDistribution = roles
        };
    }

    public async Task<PagedResult<DashboardTeachingHistoryItemBM>> GetUserTeachingHistoryAsync(
             long memberId,
             string? keyword,
             DateTime? from,
             DateTime? toExclusive,
             string? sessionStatus,
             string? staffRole,
             bool? isOnline,
             int pageNumber,
             int pageSize)
    {


        if (memberId <= 0)
            throw new ArgumentException("MemberId người dùng là bắt buộc");
        // Check MemberId có tồn tại không 

        var lentMemberExists = await _unitOfWork.MemberRepository.ExistsByIdAsync(memberId);

        if (!lentMemberExists)
            throw new ArgumentException("MemberId không tồn tại");
        SessionStatus? parsedSessionStatus = null;

        if (!string.IsNullOrWhiteSpace(sessionStatus))
        {
            if (short.TryParse(sessionStatus, out var code))
            {
                if (!Enum.IsDefined(typeof(SessionStatus), code))
                    throw new ArgumentException("Session status không hợp lệ");

                parsedSessionStatus = (SessionStatus)code;
            }
            else if (Enum.TryParse<SessionStatus>(sessionStatus, true, out var statusEnum))
            {
                parsedSessionStatus = statusEnum;
            }
            else
            {
                throw new ArgumentException("Session status không hợp lệ");
            }
        }


        var (items, total) = await _unitOfWork.DashboardRepository.GetUserTeachingHistoryAssignmentsPagedAsync(
            memberId,
            keyword,
            from,
            toExclusive,
            parsedSessionStatus.HasValue ? (short?)parsedSessionStatus : null,
            staffRole,
            isOnline,
            pageNumber,
            pageSize);

        var resultItems = items
             .Where(a => a.Session != null && a.Session.Request != null)
             .Select(a => new DashboardTeachingHistoryItemBM
             {
                 SessionId = a.SessionId,
                 SessionNo = a.Session.SubjectSession?.SessionNo
                     ?? a.Session.EventSession?.SessionNo
                     ?? 0,
                 SessionTitle =
                     a.Session.SubjectSession?.Title
                     ?? a.Session.EventSession?.Title
                     ?? string.Empty,
                 StartAt = a.Session.StartAt,
                 EndAt = a.Session.EndAt,
                 Location = a.Session.Location,
                 IsOnline = a.Session.IsOnline,
                 Role = Enum.TryParse<StaffRole>(a.StaffRole, true, out var role)
                    ? role
                    : null,
                 Status = (SessionStatus)a.Session.Status,
                 Request = _mapper.Map<RequestBM>(a.Session.Request),
                 Contract = _mapper.Map<ContractBM>(
                            a.Session.Contracts
                                .FirstOrDefault(x => x.CreatedByMemberId == memberId))
             })
             .ToList();

        var totalPages = pageSize <= 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);

        return new PagedResult<DashboardTeachingHistoryItemBM>
        {
            PageNumber = pageNumber <= 0 ? 1 : pageNumber,
            PageSize = pageSize <= 0 ? 10 : pageSize,
            TotalItems = total,
            TotalPages = totalPages,
            Items = resultItems
        };
    }

    public async Task<DashboardUserWorkloadBM> GetUserWorkloadAsync(
        long memberId,
        string? range,
        DateTime? from,
        DateTime? to)
    {
        if (memberId <= 0)
            throw new ArgumentException("MemberId người dùng là bắt buộc");

        var memberExists = await _unitOfWork.MemberRepository.ExistsByIdAsync(memberId);
        if (!memberExists)
            throw new ArgumentException("MemberId không tồn tại");

        var (currentStart, currentEndExclusive, previousStart, previousEndExclusive) =
            ResolvePeriods(range, from, to);

        var current = await CalculateWorkloadMetricsAsync(memberId, currentStart, currentEndExclusive);
        var previous = await CalculateWorkloadMetricsAsync(memberId, previousStart, previousEndExclusive);

        return new DashboardUserWorkloadBM
        {
            TotalTeachingHours = current.TotalTeachingHours,
            TotalTeachingHoursChangePercent = CalculateChangePercent(current.TotalTeachingHours, previous.TotalTeachingHours),

            CompletedSessions = current.CompletedSessions,
            CompletedSessionsChangePercent = CalculateChangePercent(current.CompletedSessions, previous.CompletedSessions),

            CanceledSessions = current.CanceledSessions,
            CanceledSessionsChangePercent = CalculateChangePercent(current.CanceledSessions, previous.CanceledSessions),

            EstimatedIncome = current.EstimatedIncome,
            EstimatedIncomeChangePercent = CalculateChangePercent(current.EstimatedIncome, previous.EstimatedIncome)
        };
    }

    private static (DateTime CurrentStart, DateTime CurrentEndExclusive, DateTime PreviousStart, DateTime PreviousEndExclusive)
        ResolvePeriods(string? range, DateTime? from, DateTime? to)
    {
        var now = VietnamTimeHelper.Now();

        // Rule precedence:
        // - If Range is provided: use Range
        // - Else if From & To are provided: use custom range
        // - Else: default This Month
        if (!string.IsNullOrWhiteSpace(range))
        {
            switch (range)
            {
                case "today":
                    {
                        var start = now.Date;
                        var endEx = start.AddDays(1);
                        var prevStart = start.AddDays(-1);
                        return (start, endEx, prevStart, start);
                    }
                case "thisweek":
                    {
                        var start = StartOfWeek(now.Date);
                        var endEx = start.AddDays(7);
                        var prevStart = start.AddDays(-7);
                        return (start, endEx, prevStart, start);
                    }
                case "thismonth":
                    {
                        var start = new DateTime(now.Year, now.Month, 1);
                        var endEx = start.AddMonths(1);
                        var prevStart = start.AddMonths(-1);
                        return (start, endEx, prevStart, start);
                    }
                case "last3months":
                    {
                        var startThisMonth = new DateTime(now.Year, now.Month, 1);
                        var start = startThisMonth.AddMonths(-2);
                        var endEx = startThisMonth.AddMonths(1);
                        var prevStart = start.AddMonths(-3);
                        return (start, endEx, prevStart, start);
                    }
                case "last6months":
                    {
                        var startThisMonth = new DateTime(now.Year, now.Month, 1);
                        var start = startThisMonth.AddMonths(-5);
                        var endEx = startThisMonth.AddMonths(1);
                        var prevStart = start.AddMonths(-6);
                        return (start, endEx, prevStart, start);
                    }
                default:
                    throw new ArgumentException("Range không hợp lệ. Giá trị có thể là today, thisweek, thismonth, last3months, last6months");
            }
        }

        if (from.HasValue && to.HasValue)
        {
            var currentStart = from.Value;
            var currentEndExclusive = to.Value.AddTicks(1); // To is inclusive

            if (currentEndExclusive <= currentStart)
                throw new ArgumentException("Khoảng thời gian không hợp lệ (To phải lớn hơn hoặc bằng From)");

            var duration = currentEndExclusive - currentStart;
            var previousEndExclusive = currentStart;
            var previousStart = currentStart - duration;

            return (currentStart, currentEndExclusive, previousStart, previousEndExclusive);
        }

        // Default: This Month
        {
            var start = new DateTime(now.Year, now.Month, 1);
            var endEx = start.AddMonths(1);
            var prevStart = start.AddMonths(-1);
            return (start, endEx, prevStart, start);
        }
    }
    private static DateTime StartOfWeek(DateTime date)
    {
        // ISO-like: Monday is the first day of the week
        var day = (int)date.DayOfWeek; // Sunday=0 ... Saturday=6   
        var delta = day == 0 ? -6 : (1 - day);
        return date.AddDays(delta).Date;
    }

    private static double CalculateChangePercent(double current, double previous)
    {
        if (Math.Abs(previous) < 1e-9)
            return Math.Abs(current) < 1e-9 ? 0 : 100;

        return (current - previous) / previous * 100.0;
    }

    private static double CalculateChangePercent(int current, int previous)
        => CalculateChangePercent((double)current, previous);

    private async Task<(double TotalTeachingHours, int CompletedSessions, int CanceledSessions, double EstimatedIncome)>
        CalculateWorkloadMetricsAsync(long memberId, DateTime startAtInclusive, DateTime endAtExclusive)
    {
        var sessions = await _unitOfWork.DashboardRepository.GetUserWorkloadSessionsAsync(memberId, startAtInclusive, endAtExclusive);

        var completed = sessions
            .Where(x => x.SessionStatus == (short)SessionStatus.Completed && x.HasCompletedAttendance)
            .ToList();

        var canceledCount = sessions.Count(x => x.SessionStatus == (short)SessionStatus.Cancelled);

        var teachingHours = completed.Sum(x =>
        {
            var duration = x.EndAt - x.StartAt;
            return duration.TotalHours < 0 ? 0 : duration.TotalHours;
        });

        var income = completed.Sum(x => (double)x.ContractAmount);

        return (
            TotalTeachingHours: teachingHours,
            CompletedSessions: completed.Count,
            CanceledSessions: canceledCount,
            EstimatedIncome: income
        );
    }

    public async Task<PagedResult<DashboardAttendanceHistoryItemBM>> GetUserAttendanceHistoryAsync(
    long memberId,
    string? keyword,
    DateTime? from,
    DateTime? toExclusive,
    bool? missingCheckin,
    bool? missingCheckout,
    int pageNumber,
    int pageSize)
    {
        if (memberId <= 0)
            throw new ArgumentException("MemberId người dùng là bắt buộc");

        var memberExists = await _unitOfWork.MemberRepository.ExistsByIdAsync(memberId);

        if (!memberExists)
            throw new ArgumentException("MemberId không tồn tại");

        var (items, total) = await _unitOfWork.DashboardRepository.GetUserAttendanceHistoryPagedAsync(
            memberId,
            keyword,
            from,
            toExclusive,
            missingCheckin,
            missingCheckout,
            pageNumber,
            pageSize);

        var resultItems = items
    .Where(a => a.Session != null && a.Session.Request != null)
    .Select(a => new DashboardAttendanceHistoryItemBM
    {
        AttendanceId = a.AttendanceId,
        CheckinAt = a.CheckinAt,
        CheckoutAt = a.CheckoutAt,
        Note = a.Note,
        AttendanceByMember = a.AttendanceByMember == null
                            ? null
                            : new MemberAttendanceBM
                            {
                                MemberId = a.AttendanceByMember.MemberId,
                                UserId = a.AttendanceByMember.UserId,
                                Email = a.AttendanceByMember.User.Email,
                                AvatarUrl = a.AttendanceByMember.AvatarUrl,
                                FullName = a.AttendanceByMember.FullName,
                                Phone = a.AttendanceByMember.Phone,
                                Team = a.AttendanceByMember.Team == null
                                    ? null
                                    : new TeamAttendanceBM
                                    {
                                        TeamId = a.AttendanceByMember.Team.TeamId,
                                        TeamName = a.AttendanceByMember.Team.TeamName
                                    }
                            },
        Session = new SessionAttendanceBM
        {
            SessionId = a.SessionId,
            SessionNo = a.Session.SubjectSession?.SessionNo
                     ?? a.Session.EventSession?.SessionNo
                     ?? 0,
            SessionTitle =
                     a.Session.SubjectSession?.Title
                     ?? a.Session.EventSession?.Title
                     ?? string.Empty,
            StartAt = a.Session.StartAt,
            EndAt = a.Session.EndAt,
            Location = a.Session.Location,
            IsOnline = a.Session.IsOnline,
            Status = (SessionStatus)a.Session.Status
        },

        Request = _mapper.Map<RequestBM>(a.Session.Request)
    })
    .ToList();

        var totalPages = pageSize <= 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);

        return new PagedResult<DashboardAttendanceHistoryItemBM>
        {
            PageNumber = pageNumber <= 0 ? 1 : pageNumber,
            PageSize = pageSize <= 0 ? 10 : pageSize,
            TotalItems = total,
            TotalPages = totalPages,
            Items = resultItems
        };
    }
    public async Task<PagedResult<DashboardTeamStatisticsBM>> GetTeamStatisticsAsync(
    long? teamId,
    string? keyword,
    DateTime? from,
    DateTime? toExclusive,
    int pageNumber,
    int pageSize)
    {
        if (teamId.HasValue && teamId <= 0)
            throw new ArgumentException("TeamId phải > 0");

        if (teamId.HasValue)
        {
            var teamExists = await _unitOfWork.TeamRepository.GetByIdAsync(teamId.Value);
            if (teamExists == null)
                throw new ArgumentException("Team không tồn tại");
        }

        keyword = keyword?.Trim();

        if (pageNumber <= 0) pageNumber = 1;
        if (pageSize <= 0) pageSize = 10;

        var rawData = await _unitOfWork.DashboardRepository
            .GetTeamStatisticsRawAsync(teamId, keyword, from, toExclusive);

        var items = rawData.Select(x =>
        {
            var avgHours = x.TotalMembers == 0
                ? 0
                : x.TotalTeachingHours / x.TotalMembers;

            var avgSessions = x.TotalMembers == 0
                ? 0
                : (double)x.TotalSessions / x.TotalMembers;

            return new DashboardTeamStatisticsBM
            {
                TeamId = x.TeamId,
                TeamName = x.TeamName,

                TotalMembers = x.TotalMembers,
                ActiveMembers = x.ActiveMembers,

                TotalSessions = x.TotalSessions,
                CompletedSessions = x.CompletedSessions,
                CanceledSessions = x.CanceledSessions,
                UpcomingSessions = x.UpcomingSessions,

                TotalTeachingHours = x.TotalTeachingHours,
                AverageTeachingHoursPerMember = avgHours,
                AverageSessionsPerMember = avgSessions
            };
        });

        var total = items.Count();

        var pagedItems = items
            .OrderByDescending(x => x.TotalSessions)
            .ThenBy(x => x.TeamName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var totalPages = pageSize <= 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);

        return new PagedResult<DashboardTeamStatisticsBM>
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalItems = total,
            TotalPages = totalPages,
            Items = pagedItems
        };
    }

    public async Task<List<DashboardTeamTopicDistributionBM>> GetTopicDistributionAsync()
    {
        var rawData = await _unitOfWork.DashboardRepository
            .GetTopicDistributionRawAsync();

        var result = rawData.Select(x => new DashboardTeamTopicDistributionBM
        {
            TopicId = x.TopicId,
            TopicName = x.TopicName,
            TeamCount = x.TeamCount
        }).ToList();

        return result;
    }

    public async Task<DashboardEquipmentStatisticsBM> GetEquipmentStatisticsAsync()
    {
        var raw = await _unitOfWork.DashboardRepository
            .GetEquipmentStatisticsRawAsync();

        var total = raw.TotalEquipment == 0 ? 1 : raw.TotalEquipment;

        return new DashboardEquipmentStatisticsBM
        {
            TotalEquipment = raw.TotalEquipment,
            AvailableEquipment = raw.Available,
            BorrowedEquipment = raw.Borrowed,
            DamagedEquipment = raw.Damaged,
            LostEquipment = raw.Lost,
            UnavailableEquipment = raw.Unavailable,

            AvailablePercent = CalcPercent(raw.Available, raw.TotalEquipment),
            BorrowedPercent = CalcPercent(raw.Borrowed, raw.TotalEquipment),
            DamagedPercent = CalcPercent(raw.Damaged, raw.TotalEquipment),
            LostPercent = CalcPercent(raw.Lost, raw.TotalEquipment),
            UnavailablePercent = CalcPercent(raw.Unavailable, raw.TotalEquipment)
        };
    }

    private static double CalcPercent(int value, int total)
    {
        if (total == 0) return 0;

        return Math.Round((double)value / total * 100, 1);
    }

    public async Task<List<DashboardEquipmentCategoryDistributionBM>> GetEquipmentCategoryDistributionAsync()
    {
        var raw = await _unitOfWork.DashboardRepository
            .GetEquipmentCategoryDistributionRawAsync();

        var total = raw.Sum(x => x.TotalEquipment);
        if (total == 0) total = 1;

        return raw.Select(x => new DashboardEquipmentCategoryDistributionBM
        {
            CategoryId = x.CategoryId,
            CategoryName = x.CategoryName,
            TotalEquipment = x.TotalEquipment,
            Percent = Math.Round((double)x.TotalEquipment / total * 100, 1)
        }).ToList();
    }

    public async Task<DashboardCourseSummaryBM> GetCourseSummaryAsync()
    {
        var raw = await _unitOfWork.DashboardRepository
            .GetCourseSummaryRawAsync();

        return new DashboardCourseSummaryBM
        {
            TotalCourses = raw.TotalCourses,
            ActiveCourses = raw.ActiveCourses,
            TotalSubjects = raw.TotalSubjects,
            TotalSubjectSessions = raw.TotalSubjectSessions
        };
    }

    public async Task<List<DashboardSubjectTopicDistributionBM>> GetSubjectTopicDistributionAsync()
    {
        var raw = await _unitOfWork.DashboardRepository
            .GetSubjectTopicDistributionRawAsync();

        var total = raw.Sum(x => x.TotalSubjects);
        if (total == 0) total = 1;

        return raw.Select(x => new DashboardSubjectTopicDistributionBM
        {
            TopicId = x.TopicId,
            TopicName = x.TopicName,
            TotalSubjects = x.TotalSubjects,
            Percent = Math.Round((double)x.TotalSubjects / total * 100, 1)
        }).ToList();
    }

    public async Task<DashboardSubjectSessionStatisticsBM> GetSubjectSessionStatisticsAsync()
    {
        var sessionsPerSubject = await _unitOfWork.DashboardRepository
            .GetSessionCountPerSubjectAsync();

        var totalSubjects = sessionsPerSubject.Count;

        var totalSubjectSessions = sessionsPerSubject.Sum();

        var avg = totalSubjects == 0
            ? 0
            : (double)totalSubjectSessions / totalSubjects;

        var max = sessionsPerSubject.Any()
            ? sessionsPerSubject.Max()
            : 0;

        var distribution = new List<DashboardSessionDistributionBM>
    {
        new()
        {
            Range = "0",
            TotalSubjects = sessionsPerSubject.Count(x => x == 0)
        },
        new()
        {
            Range = "1-5",
            TotalSubjects = sessionsPerSubject.Count(x => x >= 1 && x <= 5)
        },
        new()
        {
            Range = "6-10",
            TotalSubjects = sessionsPerSubject.Count(x => x >= 6 && x <= 10)
        },
        new()
        {
            Range = "11-15",
            TotalSubjects = sessionsPerSubject.Count(x => x >= 11 && x <= 15)
        },
        new()
        {
            Range = "16+",
            TotalSubjects = sessionsPerSubject.Count(x => x >= 16)
        }
    };

        var percentBase = totalSubjects == 0 ? 1 : totalSubjects;

        foreach (var item in distribution)
        {
            item.Percent = Math.Round((double)item.TotalSubjects / percentBase * 100, 2);
        }

        return new DashboardSubjectSessionStatisticsBM
        {
            TotalSubjects = totalSubjects,
            TotalSubjectSessions = totalSubjectSessions,
            AverageSessionsPerSubject = Math.Round(avg, 1),
            MaxSessionsPerSubject = max,
            SessionDistribution = distribution
        };
    }
    public async Task<List<DashboardPopularCourseBM>> GetPopularCoursesAsync()
    {
        var raw = await _unitOfWork.DashboardRepository
            .GetPopularCoursesRawAsync();

        return raw.Select(x => new DashboardPopularCourseBM
        {
            CourseId = x.CourseId,
            CourseName = x.CourseName,
            CourseCode = x.CourseCode,
            TotalEnrollments = x.TotalEnrollments
        }).ToList();
    }
}

