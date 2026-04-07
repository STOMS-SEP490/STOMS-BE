using AutoMapper;
using CloudinaryDotNet.Core;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Implementations;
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

                case "1year":
                    {
                        var startThisMonth = new DateTime(now.Year, now.Month, 1);

                        var start = startThisMonth.AddMonths(-11);  // 12 tháng: current + 11 tháng trước
                        var endEx = startThisMonth.AddMonths(1);

                        var prevStart = start.AddMonths(-12);       // 12 tháng trước đó
                        var prevEndEx = start;

                        return (start, endEx, prevStart, prevEndEx);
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

        var percent = (current - previous) / previous * 100.0;

        return Math.Round(percent, 2);
    }

    private static double CalculateChangePercent(int current, int previous)
        => CalculateChangePercent((double)current, previous);

    private async Task<(double TotalTeachingHours, int CompletedSessions, int CanceledSessions, double EstimatedIncome)>
        CalculateWorkloadMetricsAsync(long memberId, DateTime startAtInclusive, DateTime endAtExclusive)
    {
        var sessions = await _unitOfWork.DashboardRepository.GetUserWorkloadSessionsAsync(memberId, startAtInclusive, endAtExclusive);

        var completed = sessions
            .Where(x => x.SessionStatus == (short)SessionStatus.Completed && x.HasCompletedAttendance && x.AssignmentStatus == (short)AssignmentStatus.Approved)
            .ToList();

        var canceledCount = sessions.Count(x => x.SessionStatus == (short)SessionStatus.Cancelled && x.AssignmentStatus == (short)AssignmentStatus.Cancelled);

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
            item.Percent = Math.Round((double)item.TotalSubjects / percentBase * 100, 0);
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

    public async Task<DashboardEventSummaryBM> GetEventSummaryAsync()
    {
        var result = await _unitOfWork.DashboardRepository.GetEventSummaryAsync();

        return new DashboardEventSummaryBM
        {
            TotalEvents = result.TotalEvents,
            ActiveEvents = result.ActiveEvents,
            TotalSessions = result.TotalSessions,
            UpcomingEvents = result.UpcomingEvents
        };
    }

    public async Task<List<DashboardEventStatusDistributionBM>> GetEventStatusDistributionAsync()
    {
        var raw = await _unitOfWork
            .DashboardRepository
            .GetEventStatusDistributionRawAsync();

        var eventTotal = raw
            .Where(x => x.Status == "Active" || x.Status == "Inactive")
            .Sum(x => x.TotalEvents);

        var requestTotal = raw
            .Where(x => x.Status == "Completed" || x.Status == "Cancelled")
            .Sum(x => x.TotalEvents);

        return raw.Select(x =>
        {
            var total = (x.Status == "Active" || x.Status == "Inactive")
                ? eventTotal
                : requestTotal;

            return new DashboardEventStatusDistributionBM
            {
                Status = x.Status,
                TotalEvents = x.TotalEvents,
                Percent = total == 0
                    ? 0
                    : Math.Round((double)x.TotalEvents / total * 100, 1)
            };
        }).ToList();
    }

    public async Task<DashboardEventSessionStatisticsBM> GetEventSessionStatisticsAsync()
    {
        var sessionsPerEvent = await _unitOfWork.DashboardRepository
            .GetSessionCountPerEventAsync();

        var totalEvents = sessionsPerEvent.Count;

        var totalEventSessions = sessionsPerEvent.Sum();

        var avg = totalEvents == 0
            ? 0
            : (double)totalEventSessions / totalEvents;

        var max = sessionsPerEvent.Any()
            ? sessionsPerEvent.Max()
            : 0;

        var distribution = new List<DashboardEventSessionDistributionBM>
    {
        new()
        {
            Range = "1-5",
            TotalEvents = sessionsPerEvent.Count(x => x >= 1 && x <= 5)
        },
        new()
        {
            Range = "6-10",
            TotalEvents = sessionsPerEvent.Count(x => x >= 6 && x <= 10)
        },
        new()
        {
            Range = "11-15",
            TotalEvents = sessionsPerEvent.Count(x => x >= 11 && x <= 15)
        },
        new()
        {
            Range = "16+",
            TotalEvents = sessionsPerEvent.Count(x => x >= 16)
        }
    };

        var percentBase = totalEvents == 0 ? 1 : totalEvents;

        foreach (var item in distribution)
        {
            item.Percent = Math.Round((double)item.TotalEvents / percentBase * 100, 0);
        }

        return new DashboardEventSessionStatisticsBM
        {
            TotalEvents = totalEvents,
            TotalEventSessions = totalEventSessions,
            AverageSessionsPerEvent = Math.Round(avg, 1),
            MaxSessionsPerEvent = max,
            SessionDistribution = distribution
        };
    }

    public async Task<PagedResult<DashboardUpcomingEventBM>> GetUpcomingEventsAsync(
    string? keyword,
    DateOnly? fromDate,
    DateOnly? toDate,
    int pageNumber,
    int pageSize)
    {
        var currentDate = DateOnly.FromDateTime(VietnamTimeHelper.Now());

        var result = await _unitOfWork.DashboardRepository
            .GetUpcomingEventRequestsAsync(
                keyword,
                currentDate,
                fromDate,
                toDate,
                pageNumber,
                pageSize);

        var items = result.Requests.Select(x =>
        {
            var startDate = x.StartDate;

            return new DashboardUpcomingEventBM
            {
                RequestId = x.RequestId,
                StartDate = startDate,
                SessionsRequired = x.SessionsRequired,
                RequestCode = x.RequestCode,
                RequestName = x.RequestName,
                CustomerName = x.CustomerName,

                EventId = x.EventId!.Value,
                EventName = x.Event.EventName,
                EventCode = x.Event.EventCode,

                DaysRemaining = startDate.DayNumber - currentDate.DayNumber
            };
        }).ToList();

        var totalPages = (int)Math.Ceiling((double)result.TotalItems / pageSize);

        return new PagedResult<DashboardUpcomingEventBM>
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalItems = result.TotalItems,
            TotalPages = totalPages,
            Items = items
        };
    }
    public async Task<DashboardContractSummaryBM> GetContractSummaryAsync()
    {
        var data = await _unitOfWork.DashboardRepository.GetContractSummaryAsync();

        double paidPercent = 0;
        double unpaidPercent = 0;

        if (data.TotalContracts > 0)
        {
            paidPercent = (double)data.PaidContracts / data.TotalContracts * 100;
            unpaidPercent = (double)data.UnpaidContracts / data.TotalContracts * 100;
        }

        return new DashboardContractSummaryBM
        {
            TotalContracts = data.TotalContracts,
            PaidContracts = data.PaidContracts,
            UnpaidContracts = data.UnpaidContracts,
            PaidPercent = Math.Round(paidPercent, 2),
            UnpaidPercent = Math.Round(unpaidPercent, 2)
        };
    }

    public async Task<DashboardContractValueStatisticsBM> GetContractValueStatisticsAsync()
    {
        var data = await _unitOfWork.DashboardRepository.GetContractValueStatisticsAsync();

        decimal average = 0;

        if (data.TotalContracts > 0)
        {
            average = data.TotalValue / data.TotalContracts;
        }

        return new DashboardContractValueStatisticsBM
        {
            TotalValue = data.TotalValue,
            HighestContractValue = data.HighestValue,
            LowestContractValue = data.LowestValue,
            TotalContracts = data.TotalContracts,
            AverageValue = Math.Round(average, 0)
        };
    }

    public async Task<DashboardMemberContractSummaryBM> GetMemberContractsAsync(long memberId,
    DashboardMemberContractBM request)
    {

        var member = await _unitOfWork.MemberRepository
            .GetByIdWithDetailsAsync(memberId);

        if (member == null)
            throw new Exception("Member not found");

        var summary = await _unitOfWork.DashboardRepository
            .GetMemberContractSummaryAsync(memberId);

        var pagedContracts = await _unitOfWork.DashboardRepository
            .GetMemberContractsAsync(memberId,
                request.Keyword,
                request.FromDate,
                request.ToDate,
                request.PageNumber,
                request.PageSize);

        return new DashboardMemberContractSummaryBM
        {
            Member = new DashboardMemberInfoBM
            {
                MemberId = member.MemberId,
                UserId = member.UserId,
                RoleId = member.User.RoleId,
                TeamId = member.TeamId,
                FullName = member.FullName,
                Email = member.User.Email,
                AvatarUrl = member.AvatarUrl,
                Phone = member.Phone,
                Address = member.Address,
                Cin = member.Cin,
                BankCode = member.BankCode,
                BankName = member.BankName,
                TaxNumber = member.TaxNumber,
                TeamName = member.Team?.TeamName
            },

            TotalContracts = summary.totalContracts,
            PaidContracts = summary.paidContracts,
            UnpaidContracts = summary.unpaidContracts,
            PaidValue = summary.paidValue,
            UnpaidValue = summary.unpaidValue,

            Contracts = new PagedResult<DashboardMemberContractItemBM>
            {
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalItems = pagedContracts.TotalItems,
                TotalPages = (int)Math.Ceiling((double)pagedContracts.TotalItems / request.PageSize),

                Items = pagedContracts.Items.Select(x => new DashboardMemberContractItemBM
                {
                    ContractId = x.ContractId,
                    ContractCode = x.ContractCode,
                    Amount = x.Amount,
                    IsPaid = x.IsPaid,
                    SessionId = x.SessionId,
                    SessionTitle =
                        x.Session?.SubjectSession?.Title
                        ?? x.Session?.EventSession?.Title
                        ?? string.Empty,
                    CreatedAt = x.CreatedAt,
                    UpdatedAt = x.UpdatedAt
                }).ToList()
            }
        };
    }
    public async Task<DashboardSkillStatisticsBM> GetSkillStatisticsAsync()
    {
        var summary = await _unitOfWork.DashboardRepository
       .GetSkillStatisticsSummaryAsync();

        var distribution = await _unitOfWork.DashboardRepository
            .GetSkillDistributionAsync();

        var averageSkills = summary.MembersWithSkill == 0
            ? 0
            : (double)summary.TotalMemberSkills / summary.MembersWithSkill;

        var topSkill = distribution.FirstOrDefault();

        return new DashboardSkillStatisticsBM
        {
            TotalSkills = summary.TotalSkills,
            ActiveSkills = summary.ActiveSkills,
            AverageSkillsPerMember = Math.Round(averageSkills, 1),

            TopSkillName = topSkill.SkillName,
            TopSkillUsageCount = topSkill.MemberCount,

            SkillDistribution = distribution.Select(x => new SkillDistributionItemBM
            {
                SkillId = x.SkillId,
                SkillName = x.SkillName,
                MemberCount = x.MemberCount
            }).ToList()
        };
    }

    public async Task<List<DashboardWalletSummaryBM>> GetWalletSummaryAsync(DashboardWalletBMRequest request)
    {
        var (from, to) = ResolveDateRange(request.Range,request.From,request.To);

        if (request.WalletId.HasValue)
        {
            var checkWallet = await _unitOfWork.WalletRepository.GetByIdAsync(request.WalletId.Value);

            if (checkWallet == null)
            {
                throw new ArgumentException("Wallet not found.");
            }
        }
        var wallets = await _unitOfWork
         .DashboardRepository
         .GetWalletsWithTransactionsAsync(request.WalletId);

        var result = wallets.Select(w =>
        {
            var transactions = w.Transactions
            .Where(t => t.TransactionDate >= from && t.TransactionDate < to);

            var contributions = transactions.Where(t => t.Transactiontype == 2);

            var expenses = transactions.Where(t => t.Transactiontype == 1);

            var totalContribution = contributions.Sum(x => x.Amount);
            var totalExpense = expenses.Sum(x => x.Amount);

            var contributionCount = contributions.Count();
            var expenseCount = expenses.Count();

            return new DashboardWalletSummaryBM
            {
                Balance = w.Balance,
                UpdatedAt = w.UpdatedAt,
                Description = w.Description,
                TotalContribution = totalContribution,
                WalletId = w.WalletId,
                WalletName = w.WalletName,
                TotalExpense = totalExpense,

                TotalContributionTransactions = contributionCount,

                TotalExpenseTransactions = expenseCount,

                TotalContributors = transactions
                .Where(t => t.Transactiontype == 2)
                .Select(t => t.CreatedBy)
                .Distinct()
                .Count(),

                AverageContribution = contributionCount == 0
                    ? 0
                    : totalContribution / contributionCount
            };
        }).ToList();

        return result;
    }

    private (DateTime from, DateTime to) ResolveDateRange(string? range, DateTime? from, DateTime? to)
    {
        var now = VietnamTimeHelper.Now();

        // Priority 1: Range
        if (!string.IsNullOrWhiteSpace(range))
        {
            switch (range.Trim().ToLower())
            {
                case "today":
                    {
                        var start = now.Date;
                        var endEx = start.AddDays(1);
                        return (start, endEx);
                    }

                case "thisweek":
                    {
                        var start = StartOfWeek(now.Date);
                        var endEx = start.AddDays(7);
                        return (start, endEx);
                    }

                case "thismonth":
                    {
                        var start = new DateTime(now.Year, now.Month, 1);
                        var endEx = start.AddMonths(1);
                        return (start, endEx);
                    }

                case "last3months":
                    {
                        var startThisMonth = new DateTime(now.Year, now.Month, 1);
                        var start = startThisMonth.AddMonths(-2);
                        var endEx = startThisMonth.AddMonths(1);
                        return (start, endEx);
                    }

                case "last6months":
                    {
                        var startThisMonth = new DateTime(now.Year, now.Month, 1);
                        var start = startThisMonth.AddMonths(-5);
                        var endEx = startThisMonth.AddMonths(1);
                        return (start, endEx);
                    }

                case "1year":
                    {
                        var startThisMonth = new DateTime(now.Year, now.Month, 1);
                        var start = startThisMonth.AddMonths(-11);
                        var endEx = startThisMonth.AddMonths(1);
                        return (start, endEx);
                    }

                default:
                    throw new ArgumentException("Range không hợp lệ.");
            }
        }

        // Priority 2: Custom range
        if (from.HasValue && to.HasValue)
        {
            var fromStart = from.Value;
            var toEx = to.Value.AddTicks(1); // inclusive To

            if (toEx <= from)
                throw new ArgumentException("Khoảng thời gian không hợp lệ (To phải >= From)");

            return (fromStart, toEx);
        }

        // Default: This Month
        {
            var start = new DateTime(now.Year, now.Month, 1);
            var endEx = start.AddMonths(1);
            return (start, endEx);
        }
    }

    public async Task<List<DashboardWalletMetricsBM>> GetWalletMetricsAsync(DashboardWalletBMRequest request)
    {

        if (request.WalletId.HasValue)
        {
            var checkWallet = await _unitOfWork.WalletRepository.GetByIdAsync(request.WalletId.Value);

            if (checkWallet == null)
            {
                throw new ArgumentException("Wallet not found.");
            }
        }
        var wallets = await _unitOfWork
         .DashboardRepository
         .GetWalletsWithTransactionsAsync(request.WalletId);

        var (currentStart, currentEnd, previousStart, previousEnd) =
            ResolvePeriods(request.Range, request.From, request.To);
      
        var result = new List<DashboardWalletMetricsBM>();

        foreach (var wallet in wallets)
        {
            var current = await _unitOfWork.DashboardRepository
                .GetWalletMetricsAsync(wallet.WalletId, currentStart, currentEnd);

            var previous = await _unitOfWork.DashboardRepository
                .GetWalletMetricsAsync(wallet.WalletId, previousStart, previousEnd);

            var currentNet = current.TotalContribution - current.TotalExpense;
            var previousNet = previous.TotalContribution - previous.TotalExpense;

            result.Add(new DashboardWalletMetricsBM
            {
                WalletId = wallet.WalletId,
                WalletName = wallet.WalletName,

                TotalContribution = current.TotalContribution,

                TotalContributionChangePercent =
                 CalculateChangePercent((double)current.TotalContribution, (double)previous.TotalContribution),

                TotalExpense = current.TotalExpense,

                TotalExpenseChangePercent =
                 CalculateChangePercent((double)current.TotalExpense, (double)previous.TotalExpense),

                NetAmount = currentNet,

                NetAmountChangePercent =
                   CalculateChangePercent((double)currentNet, (double)previousNet)
            });
        }

        return result;
    }
    public async Task<List<DashboardWalletTopContributorsResultBM>> GetWalletTopContributorsAsync(
    DashboardWalletTopContributorsBM request)
    {
       
        var (from, to) = ResolveDateRange(request.Range,request.From,request.To);

        if (request.WalletId.HasValue)
        {
            var wallet = await _unitOfWork.WalletRepository.GetByIdAsync(request.WalletId.Value);

            if (wallet == null)
                throw new ArgumentException("Wallet not found.");
        }

        var transactions = await _unitOfWork.DashboardRepository
            .GetContributionTransactionsAsync(request.WalletId, from, to);

        var top = request.Top;

        var result = transactions
            .GroupBy(t => new { t.WalletId, t.Wallet.WalletName })
            .Select(walletGroup =>
            {
                var contributors = walletGroup
                    .Where(t => t.CreatedByNavigation != null)
                    .GroupBy(t => t.CreatedBy)
                    .Select(g =>
                    {
                        var member = g.First().CreatedByNavigation;

                        return new DashboardWalletContributorBM
                        {
                            MemberId = member.MemberId,
                            UserId = member.UserId,
                            RoleId = member.User.RoleId,
                            TeamId = member.TeamId,
                            FullName = member.FullName,
                            Email = member.User.Email,
                            AvatarUrl = member.AvatarUrl,
                            Phone = member.Phone,
                            Address = member.Address,
                            Cin = member.Cin,
                            BankCode = member.BankCode,
                            BankName = member.BankName,
                            TaxNumber = member.TaxNumber,
                            TeamName = member.Team?.TeamName,
                            TotalContribution = (double)g.Sum(x => x.Amount)
                        };
                    })
                    .OrderByDescending(x => x.TotalContribution)
                    .Take(top)
                    .ToList();

                return new DashboardWalletTopContributorsResultBM
                {
                    WalletId = walletGroup.Key.WalletId,
                    WalletName = walletGroup.Key.WalletName,
                    TotalFund = walletGroup.Sum(x => x.Amount),
                    TopContributors = contributors
                };
            })
            .ToList();

        return result;
    }

    public async Task<DashboardRequestSummaryBM> GetRequestSummaryAsync(DashboardSessionRequestBM request)
    {
        var (from, to) = ResolveDateRange(request.Range, request.From, request.To);

        var result = await _unitOfWork.DashboardRepository.GetRequestSummaryAsync(from, to);

        return new DashboardRequestSummaryBM
        {
            TotalRequests = result.TotalRequests,
            PendingRequests = result.PendingRequests,
            RejectedRequests = result.RejectedRequests,
            ApprovedRequests = result.ApprovedRequests,
            AssigningRequests = result.AssigningRequests,
            PublishedRequests = result.PublishedRequests,
            CompletedRequests = result.CompletedRequests,
            CancelledRequests = result.CancelledRequests
        };
    }

    public async Task<DashboardSessionSummaryBM> GetSessionSummaryAsync(DashboardSessionRequestBM request)
    {
        var (from, to) = ResolveDateRange(request.Range, request.From, request.To);

        var result = await _unitOfWork.DashboardRepository.GetSessionSummaryAsync(from, to);

        return new DashboardSessionSummaryBM
        {
            TotalSessions = result.TotalSessions,
            PendingSessions = result.PendingSessions,
            ApprovedSessions = result.ApprovedSessions,
            RejectedSessions = result.RejectedSessions,
            AssigningSessions = result.AssigningSessions,
            AssignmentRejectedSessions = result.AssignmentRejectedSessions,
            AssignedSessions = result.AssignedSessions,
            CancelledSessions = result.CancelledSessions,
            OngoingSessions = result.OngoingSessions,
            CompletedSessions = result.CompletedSessions
        };
    }
}

