using AutoMapper;
using CloudinaryDotNet.Core;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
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
                                Email = a.AttendanceByMember.Email ?? a.AttendanceByMember.User?.Email,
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
                UserId = member.UserId ?? 0,
                RoleId = member.User?.RoleId ?? 0,
                TeamId = member.TeamId,
                FullName = member.FullName,
                Email = member.Email ?? member.User?.Email,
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
        var (from, to) = ResolveDateRange(request.Range, request.From, request.To);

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

        var (from, to) = ResolveDateRange(request.Range, request.From, request.To);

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
                            UserId = member.UserId ?? 0,
                            RoleId = member.User?.RoleId ?? 0,
                            TeamId = member.TeamId,
                            FullName = member.FullName,
                            Email = member.Email ?? member.User?.Email,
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

    public async Task<byte[]> ExportDashboardAsync(long exportedByMemberId, DateTime? startAt, DateTime? endAt, IReadOnlyCollection<int> sheetTypes)
    {
        if (!startAt.HasValue || !endAt.HasValue)
        {
            throw new ArgumentException("StartAt and EndAt are required.");
        }

        if (startAt.HasValue && endAt.HasValue && startAt > endAt)
        {
            throw new ArgumentException("StartAt must be less than or equal to EndAt.");
        }

        var selectedSheetTypes = (sheetTypes ?? [])
            .Distinct()
            .Where(SheetTypeMap.ContainsKey)
            .ToList();

        if (selectedSheetTypes.Count == 0)
        {
            throw new ArgumentException("SheetTypes must contain at least one valid sheet type.");
        }

        var templatePath = Path.Combine(AppContext.BaseDirectory, "Templates", "STOMS_TemplateReports.xlsx");
        if (!File.Exists(templatePath))
        {
            throw new FileNotFoundException("Excel template file was not found.", templatePath);
        }

        using var workbook = new XLWorkbook(templatePath);
        RemoveUnselectedSheets(workbook, selectedSheetTypes);

        // Lấy thông tin người xuất
        var exportedBy = await _unitOfWork.MemberRepository.GetByIdAsync(exportedByMemberId);
        var exportedByName = exportedBy?.FullName ?? "Unknown";
        var exportedAt = VietnamTimeHelper.Now();

        foreach (var sheetType in selectedSheetTypes)
        {
            var sheetName = SheetTypeMap[sheetType];
            if (!workbook.TryGetWorksheet(sheetName, out var worksheet))
            {
                continue;
            }

            // Điền metadata vào sheet
            FillSheetMetadata(worksheet, exportedByName, exportedAt, startAt, endAt);

            var rows = await QuerySheetRowsAsync(sheetType, startAt, endAt);
            FillSheetData(worksheet, rows, sheetType);

            if (sheetType == 1)
            {
                UpdateRequestSummaryTable(worksheet, rows);
            }

            if (sheetType == 2)
            {
                UpdateSessionSummaryTable(worksheet, rows);
                MergeSessionRequestCodeCells(worksheet, rows);
            }

            if (sheetType == 3)
            {
                MergeAssignmentGroupCells(worksheet, rows);
                UpdateAssignmentSummaryTable(worksheet, rows);
            }

            if (sheetType == 4)
            {
                MergeAttendanceGroupCells(worksheet, rows);
                UpdateAttendanceSummaryTable(worksheet, rows);
            }

            if (sheetType == 5)
            {
                MergeTaskGroupCells(worksheet, rows);
                UpdateTaskSummaryTable(worksheet, rows);
            }

            if (sheetType == 6)
            {
                UpdateContributionSummaryTable(worksheet, rows);
            }

        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void FillSheetMetadata(IXLWorksheet worksheet, string exportedByName, DateTime exportedAt, DateTime? startAt, DateTime? endAt)
    {
        var usedRange = worksheet.RangeUsed();
        if (usedRange == null) return;

        // Tìm ô giá trị: scan sang phải, lấy ô đầu tiên sau khi thoát khỏi merged range của label
        IXLCell GetValueCell(IXLCell labelCell)
        {
            var row = labelCell.Address.RowNumber;
            var labelCol = labelCell.Address.ColumnNumber;

            // Nếu label bị merge, bắt đầu từ cột sau merge
            var startCol = labelCol;
            if (labelCell.IsMerged())
            {
                var mergeRange = labelCell.MergedRange();
                startCol = mergeRange!.LastColumn().ColumnNumber();
            }

            // Scan sang phải, bỏ qua các ô merge liên tiếp với label
            for (var c = startCol + 1; c <= startCol + 15; c++)
            {
                var candidate = worksheet.Cell(row, c);
                
                // Nếu ô này merge và first cell của merge nằm trước startCol → skip
                if (candidate.IsMerged())
                {
                    var firstCell = candidate.MergedRange()?.FirstCell();
                    if (firstCell != null && firstCell.Address.ColumnNumber <= startCol)
                        continue;
                }
                
                // Ô này là ô độc lập hoặc first cell của merge mới → dùng
                return candidate;
            }
            
            return worksheet.Cell(row, startCol + 1);
        }

        foreach (var cell in usedRange.Cells())
        {
            var text = cell.GetString().Trim();
            if (string.IsNullOrWhiteSpace(text)) continue;

            if (text.Contains("NGƯỜI XUẤT BÁO CÁO", StringComparison.OrdinalIgnoreCase))
            {
                var vc = GetValueCell(cell);
                vc.Value = exportedByName;
            }
            else if (text.Contains("THỜI GIAN XUẤT", StringComparison.OrdinalIgnoreCase))
            {
                var vc = GetValueCell(cell);
                vc.Value = exportedAt;
                vc.Style.DateFormat.Format = "dd/mm/yyyy hh:mm:ss";
            }
            else if (text.Equals("TỪ NGÀY", StringComparison.OrdinalIgnoreCase))
            {
                var vc = GetValueCell(cell);
                vc.Value = startAt ?? exportedAt.Date;
                vc.Style.DateFormat.Format = "dd/mm/yyyy hh:mm:ss";
            }
            else if (text.Equals("ĐẾN NGÀY", StringComparison.OrdinalIgnoreCase))
            {
                var vc = GetValueCell(cell);
                vc.Value = endAt ?? exportedAt.Date;
                vc.Style.DateFormat.Format = "dd/mm/yyyy hh:mm:ss";
            }
        }
    }



    private async Task<List<List<object?>>> QuerySheetRowsAsync(int sheetType, DateTime? startAt, DateTime? endAt)
    {
        return sheetType switch
        {
            1 => await QueryRequestRowsAsync(startAt, endAt),
            2 => await QuerySessionRowsAsync(startAt, endAt),
            3 => await QueryAssignmentRowsAsync(startAt, endAt),
            4 => await QueryAttendanceRowsAsync(startAt, endAt),
            5 => await QueryTaskRowsAsync(startAt, endAt),
            6 => await QueryContributionRowsAsync(startAt, endAt),
            7 => await QueryTransactionRowsAsync(startAt, endAt),
            _ => []
        };
    }

    private async Task<List<List<object?>>> QueryRequestRowsAsync(DateTime? startAt, DateTime? endAt)
    {
        var data = await _unitOfWork.RequestRepository
    .GetRequestsForExportAsync(startAt, endAt);

        return data.Select(x => new List<object?>
        {
            x.RequestCode,                          // MÃ YÊU CẦU
            x.RequestName,                          // TÊN YÊU CẦU
            x.CustomerName,                         // TÊN KHÁCH HÀNG
            GetRequestType(x),                      // THỂ LOẠI
            x.IsContinuous ? "Liên tục" : "Từng buổi",             // DIỄN RA LIÊN TỤC
            x.StartDate,                            // NGÀY BẮT ĐẦU
            x.SessionsRequired,                     // SỐ BUỔI

            x.Sessions.Count(s => s.Status == (short)SessionStatus.Completed),                     //  HOÀN THÀNH

            GetRequestStatusText(x.Status),
            x.ProgramCoordinator?.FullName,
            x.ApprovedByMember?.FullName,
            x.CreatedAt,
            x.ApprovedAt,
            x.UpdatedAt,
            x.Note,
            x.Reason
        }).ToList();
    }
    private static string GetRequestStatusText(short status)
    {
        return status switch
        {
            1 => "Chờ duyệt",
            2 => "Từ chối",
            3 => "Đã duyệt",
            4 => "Chờ duyệt phân công",
            5 => "Đã công bố",
            6 => "Hoàn thành",
            7 => "Huỷ",
            _ => "Không xác định"
        };
    }

    private static string GetRequestType(Request x)
    {
        if (x.EventId.HasValue)
            return "Sự kiện";

        if (x.CourseId.HasValue)
            return "Chương trình học";

        if (x.SubjectId.HasValue)
            return "Môn học";

        return "Khác";
    }

    private async Task<List<List<object?>>> QuerySessionRowsAsync(DateTime? startAt, DateTime? endAt)
    {
        var data = await _unitOfWork.SessionRepository
            .GetSessionsForExportAsync(startAt, endAt);

        return data.Select(x => new List<object?>
        {
            x.Request?.RequestCode,                             // 1  MÃ YÊU CẦU
            x.SessionNo,                                        // 2  BUỔI
            x.SubjectSession?.Title ?? x.EventSession?.Title,   // 3  TIÊU ĐỀ
            GetSessionDescription(x),                           // 4  MÔ TẢ
            GetSessionType(x),                                  // 5  THỂ LOẠI
            GetSessionTopic(x),                                 // 6  CHỦ ĐỀ
            x.StartAt,                                          // 7  THỜI GIAN BẮT ĐẦU
            x.EndAt,                                            // 8  THỜI GIAN KẾT THÚC
            GetSessionDuration(x),                              // 9  THỜI LƯỢNG (H)
            GetSessionStatusText(x.Status),                     // 10 TRẠNG THÁI  ← index 9 (0-based)
            x.IsOnline == true ? "Y" : "N",                     // 11 ONLINE (Y/N)
            x.Location,                                         // 12 ĐỊA ĐIỂM
            x.TeachersRequired,                                 // 13 SỐ GIẢNG VIÊN YÊU CẦU
            x.TasRequired,                                      // 14 SỐ TRỢ GIẢNG YÊU CẦU
            x.TeamSessions?.Count ?? 0,                         // 15 SỐ NHÓM PHỤ TRÁCH
            x.CreatedAt,                                        // 16 THỜI GIAN TẠO
            x.UpdatedAt,                                        // 17 CẬP NHẬT LẦN CUỐI
            x.Notes                                             // 18 GHI CHÚ
        }).ToList();
    }
    private static string? GetSessionDescription(Session x)
    {
        return x.SubjectSession?.Description
            ?? x.EventSession?.Description;
    }

    private static TimeSpan? GetSessionDuration(Session x)
    {
        if (x.SubjectSession?.Duration != null)
            return x.SubjectSession.Duration;

        if (x.EventSession?.Duration != null)
            return x.EventSession.Duration;

        return null;
    }
    private static string GetSessionType(Session x)
    {
        if (x.EventSession != null)
            return "Sự kiện";

        if (x.SubjectSession != null)
            return "Môn học";

        return "Khác";
    }
    private static string GetSessionStatusText(short status)
    {
        return status switch
        {
            1 => "Chờ duyệt",
            2 => "Đã duyệt",
            3 => "Từ chối",
            4 => "Đã phân công",
            5 => "Từ chối phân công",
            6 => "Duyệt phân công",
            7 => "Huỷ",
            8 => "Đang diễn ra",
            9 => "Hoàn thành",
            _ => "Không xác định"
        };
    }

    private static string GetSessionTopic(Session x)
    {
        if (x.SubjectSession?.Subject?.Topic != null)
            return x.SubjectSession.Subject.Topic.TopicName;

        if (x.EventSession?.EventSessionTopics != null)
        {
            return string.Join(", ",
                x.EventSession.EventSessionTopics
                    .Where(t => t.Topic != null)
                    .Select(t => t.Topic.TopicName));
        }

        return "";
    }

    private async Task<List<List<object?>>> QueryAssignmentRowsAsync(DateTime? startAt, DateTime? endAt)
    {
        var data = await _unitOfWork.AssignmentRepository
            .GetAssignmentsForExportAsync(startAt, endAt);

        return data.Select(x => new List<object?>
    {
        x.Session?.Request?.RequestCode,                  // 1
        x.Session?.SessionNo,                             // 2
        GetSessionTopic(x.Session),                       // 3

        x.Session?.StartAt,                               // 4
        x.Session?.EndAt,                                 // 5
        GetSessionStatusText(x.Session?.Status ?? 0),     // 6

        x.Session?.TeachersRequired,                      // 7
        x.Session?.TasRequired,                           // 8
        x.Session?.TeamSessions?.Count ?? 0,              // 9

        x.Session?.TeamSessions?
            .Select(ts => ts.Team?.TeamName)
            .FirstOrDefault(),                            // 10 (basic)

        x.StaffMember?.FullName,                          // 11

        GetSystemRoleText(x.StaffMember?.User?.RoleId ?? 0),            // 12
        GetAssignmentRoleText(x.StaffRole),                         // 13 (nếu giống)

        GetAssignmentStatusText(x.Status),                // 14

        x.AssignedByMember?.FullName,                     // 15
        x.ApprovedByMember?.FullName,                     // 16                               
        x.AssignedAt,                                    // 17   
        x.ApprovedAt, // 18
         x.Reason, // 19
    }).ToList();
    }
    private static string GetAssignmentStatusText(short status)
    {
        return status switch
        {
            1 => "Chờ phân công",
            2 => "Đã duyệt",
            3 => "Bị từ chối",
            4 => "Bị hủy",
            _ => "Không xác định"
        };
    }

    private static string GetAssignmentRoleText(string? roleAssign)
    {
        if (string.IsNullOrWhiteSpace(roleAssign))
            return "Không xác định";

        return roleAssign.ToLower() switch
        {
            "ta" => "Sinh viên",
            "teacher" => "Giảng viên",
            _ => "Không xác định"
        };
    }
    private static string GetSystemRoleText(long roleId)
    {
        return roleId switch
        {
            1 => "Quản lý",
            2 => "Trưởng nhóm",
            3 => "Điều phối viên",
            4 => "Giảng viên",
            5 => "Sinh viên",
            6 => "Quản lí thiết bị",
            _ => "Không xác định"
        };
    }
    private async Task<List<List<object?>>> QueryAttendanceRowsAsync(DateTime? startAt, DateTime? endAt)
    {
        var data = await _unitOfWork.AttendanceRepository
            .GetAttendancesForExportAsync(startAt, endAt);

        return data.Select(x => new List<object?>
        {
            x.Session?.Request?.RequestCode,                            // 0  MÃ YÊU CẦU
            x.Session?.SessionNo,                                       // 1  BUỔI
            x.Member?.FullName,                                         // 2  TÊN THÀNH VIÊN
            GetSystemRoleText(x.Member?.User?.RoleId ?? 0),             // 3  VAI TRÒ
            GetAssignmentRoleText(GetStaffRoleFromAssignment(x)),        // 4  VAI TRÒ THAM GIA
            (object?)(x.CheckinAt.HasValue ? x.CheckinAt : "Thiếu check-in"),   // 5  GIỜ CHECK-IN
            (object?)(x.CheckoutAt.HasValue ? x.CheckoutAt : (x.CheckinAt.HasValue ? "Thiếu check-out" : null)), // 6  GIỜ CHECK-OUT
            x.Imgcheckin,                                               // 7  ẢNH CHECK-IN
            x.Imgcheckout,                                              // 8  ẢNH CHECK-OUT
            x.AttendanceByMember?.FullName,                             // 9  NGƯỜI ĐIỂM DANH
            GetSystemRoleText(x.AttendanceByMember?.User?.RoleId ?? 0), // 10 VAI TRÒ NGƯỜI ĐIỂM DANH
            x.Note                                                      // 11 GHI CHÚ
        }).ToList();
    }

    private static string? GetStaffRoleFromAssignment(Attendance x)
    {
        return x.Session?.Assignments?
            .FirstOrDefault(a => a.StaffMemberId == x.MemberId)
            ?.StaffRole;
    }

    private static string GetAttendanceStatusText(DateTime? checkinAt, DateTime? checkoutAt)
    {
        if (checkinAt == null)  return "Chưa check-in";
        if (checkoutAt == null) return "Thiếu check-out";
        return "Đã check-out";
    }
    private async Task<List<List<object?>>> QueryTaskRowsAsync(DateTime? startAt, DateTime? endAt)
    {
        var data = await _unitOfWork.TaskReportRepository
            .GetTaskReportsForExportAsync(startAt, endAt);

        return data.Select(x =>
        {
            var expense = x.Expenses?.FirstOrDefault();
            return new List<object?>
            {
                x.Request?.RequestCode,                             // 0  MÃ YÊU CẦU
                x.SessionId.HasValue ? (object?)x.Session?.SessionNo : null, // 1  BUỔI
                x.Title,                                            // 2  TIÊU ĐỀ CÔNG VIỆC
                x.Member?.FullName,                                 // 3  TÊN THÀNH VIÊN
                GetSystemRoleText(x.Member?.User?.RoleId ?? 0),     // 4  VAI TRÒ
                x.Member?.Team?.TeamName,                           // 5  TÊN NHÓM
                x.StartAt,                                          // 6  GIỜ CHUẨN BỊ
                x.EndAt,                                            // 7  GIỜ KẾT THÚC
                x.Description,                                      // 8  MÔ TẢ CÔNG VIỆC
                x.CreatedAt,                                        // 9  THỜI GIAN TẠO
                expense?.Amount != null ? (object?)expense.Amount.Value.ToString("#,##0") : null, // 10 SỐ TIỀN CHI
                expense?.Description,                               // 11 MÔ TẢ KHOẢN CHI
                expense?.PaymentImg,                                // 12 HÌNH ẢNH GIAO DỊCH
                expense != null ? GetExpenseStatusText(expense.Status) : null, // 13 TRẠNG THÁI
                expense?.ApprovedByMember?.FullName,                // 14 NGƯỜI DUYỆT
                expense?.RejectReason,                              // 15 LÝ DO TỪ CHỐI
                expense?.ApprovedAt                                 // 16 THỜI GIAN DUYỆT
            };
        }).ToList();
    }

    private static string GetExpenseStatusText(short status) => status switch
    {
        (short)ExpenseStatus.Pending  => "Chờ duyệt",
        (short)ExpenseStatus.Approved => "Đã duyệt",
        (short)ExpenseStatus.Rejected => "Từ chối",
        _ => "Không xác định"
    };

    private async Task<List<List<object?>>> QueryContributionRowsAsync(DateTime? startAt, DateTime? endAt)
    {
        var data = await _unitOfWork.ContributionRepository
            .GetContributionsForExportAsync(startAt, endAt);

        return data.Select(x => new List<object?>
        {
            x.Member?.FullName,                                         // 0  TÊN THÀNH VIÊN
            GetSystemRoleText(x.Member?.User?.RoleId ?? 0),             // 1  VAI TRÒ
            x.Member?.Team?.TeamName,                                   // 2  TÊN NHÓM
            x.Amount != null ? (object?)x.Amount.Value.ToString("#,##0") : null, // 3  SỐ TIỀN
            x.Transaction?.Wallet?.WalletName,                          // 4  QUỸ TIẾP NHẬN
            x.Description,                                              // 5  NỘI DUNG
            x.PaymentImg,                                               // 6  HÌNH ẢNH GIAO DỊCH
            x.Transaction?.TransactionDate,                             // 7  NGÀY GIAO DỊCH
            x.Transaction?.CreatedAt                                                 // 8  NGÀY TẠO
        }).ToList();
    }

    private async Task<List<List<object?>>> QueryTransactionRowsAsync(DateTime? startAt, DateTime? endAt)
    {
        var data = await _unitOfWork.TransactionRepository
            .GetTransactionsForExportAsync(startAt, endAt);

        return data.Select(x =>
        {
            // Lấy thông tin liên kết từ Expense → TaskReport → Session → Request
            var expense      = x.Expenses?.FirstOrDefault();
            var taskReport   = expense?.TaskReport;
            var session      = taskReport?.Session;
            var request      = session?.Request;

            // Lấy thông tin thành viên:
            // - Giao dịch Thu (type=2): lấy từ Contribution
            // - Giao dịch Chi (type=1): lấy từ Member của TaskReport
            var contribution  = x.Contributions?.FirstOrDefault();
            var linkedMember  = x.Transactiontype == 2
                ? contribution?.Member
                : taskReport?.Member;

            return new List<object?>
            {
                x.Wallet?.WalletName,                                           // 0  QUỸ TIẾP NHẬN
                GetTransactionTypeText(x.Transactiontype),                      // 1  LOẠI GIAO DỊCH
                x.Amount.ToString("#,##0"),                                     // 2  SỐ TIỀN
                x.TransactionDate,                                              // 3  NGÀY GIAO DỊCH
                x.CreatedByNavigation?.FullName,                                // 4  NGƯỜI TẠO
                x.Transactiontype == 2 ? contribution?.PaymentImg : expense?.PaymentImg, // 5  HÌNH ẢNH GIAO DỊCH
                x.Description,                                                  // 6  NỘI DUNG
                request?.RequestCode,                                           // 7  MÃ YÊU CẦU
                session?.SessionNo,                                             // 8  BUỔI
                taskReport?.Title,                                              // 9  TIÊU ĐỀ CÔNG VIỆC
                linkedMember?.FullName,                                         // 10 TÊN THÀNH VIÊN
                linkedMember != null ? GetSystemRoleText(linkedMember.User?.RoleId ?? 0) : null, // 11 VAI TRÒ
                linkedMember?.Team?.TeamName,                                   // 12 TÊN NHÓM
                taskReport?.StartAt,                                            // 13 GIỜ CHUẨN BỊ
                taskReport?.EndAt                                               // 14 GIỜ KẾT THÚC
            };
        }).ToList();
    }

    private static string GetTransactionTypeText(short type) => type switch
    {
        1 => "Khoản chi",
        2 => "Đóng góp",
        _ => "Khác"
    };

    private static IQueryable<T> ApplyDateFilter<T>(
        IQueryable<T> query,
        System.Linq.Expressions.Expression<Func<T, DateTime?>> dateSelector,
        DateTime? startAt,
        DateTime? endAt)
    {
        var parameter = dateSelector.Parameters[0];
        var dateBody = dateSelector.Body;
        System.Linq.Expressions.Expression? filterBody = null;

        if (startAt.HasValue)
        {
            var startExpr = System.Linq.Expressions.Expression.GreaterThanOrEqual(
                dateBody,
                System.Linq.Expressions.Expression.Constant((DateTime?)startAt.Value));

            filterBody = filterBody == null
                ? startExpr
                : System.Linq.Expressions.Expression.AndAlso(filterBody, startExpr);
        }

        if (endAt.HasValue)
        {
            var endExclusive = endAt.Value.AddDays(1);
            var endExpr = System.Linq.Expressions.Expression.LessThan(
                dateBody,
                System.Linq.Expressions.Expression.Constant((DateTime?)endExclusive));

            filterBody = filterBody == null
                ? endExpr
                : System.Linq.Expressions.Expression.AndAlso(filterBody, endExpr);
        }

        if (filterBody == null)
        {
            return query;
        }

        var lambda = System.Linq.Expressions.Expression.Lambda<Func<T, bool>>(filterBody, parameter);
        return query.Where(lambda);
    }

    private static void FillSheetData(IXLWorksheet worksheet, IReadOnlyList<List<object?>> rows, int sheetType = 0)
    {
        const int dataStartRow = 9;
        var footerStartRow = GetFooterStartRow(worksheet, dataStartRow);

        if (rows.Count > 0)
        {
            worksheet.Row(footerStartRow).InsertRowsAbove(rows.Count);
        }
        // Column indexes (0-based) of status fields per sheet type
        var statusColIndexes = sheetType switch
        {
            1 => new[] { 8 },       // TRẠNG THÁI - sheet YÊU CẦU TỔ CHỨC
            2 => new[] { 9 },       // TRẠNG THÁI - sheet BUỔI TỔ CHỨC
            3 => new[] { 5, 13 },   // TRẠNG THÁI BUỔI + TRẠNG THÁI PHÂN CÔNG
            5 => new[] { 13 },      // TRẠNG THÁI KHOẢN CHI - sheet BẢNG CÔNG VIỆC
            _ => Array.Empty<int>()
        };

        for (var i = 0; i < rows.Count; i++)
        {
            var targetRow = dataStartRow + i;
            var rowData = rows[i];

            var row = worksheet.Row(targetRow);
            row.Height = 24;

            for (var col = 0; col < rowData.Count; col++)
            {
                var cell = worksheet.Cell(targetRow, col + 1);
                SetCellValue(cell, rowData[col]);
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                if (statusColIndexes.Contains(col))
                {
                    ApplyStatusFontColor(cell, rowData[col]?.ToString());
                }
            }

            // Sheet 4: không tô màu hàng
        }

        worksheet.Columns().AdjustToContents();
    }

    private static void ApplyStatusFontColor(IXLCell cell, string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return;

        // (background, fontColor)
        var style = status.Trim() switch
        {
            // Request statuses (sheet 1),  // Expense statuses (sheet 5)
            "Chờ duyệt"         => ("#FFF8E1", "#B36B00"),
            "Từ chối"           => ("#FFF0F0", "#CC0000"),
            "Đã duyệt"              => ("#E8F5E9", "#2E7D32"),
            "Chờ duyệt phân công"   => ("#E8F4FD", "#1565C0"),
            "Đã công bố"        => ("#F3EEF9", "#6A1B9A"),
            "Hoàn thành"        => ("#C8E6C9", "#1B5E20"),
            "Huỷ"               => ("#F5F5F5", "#616161"),
            // Session statuses (sheet 2)
            "Chờ phân công"     => ("#FFF8E1", "#B36B00"),
            "Từ chối phân công" => ("#FFF0F0", "#9F1239"),  // rose-50 / rose-800
            "Duyệt phân công"   => ("#EEF2FF", "#4338CA"),  // indigo-50 / indigo-700
            "Đang diễn ra"      => ("#ECFEFF", "#0E7490"),  // cyan-50 / cyan-700
            "Đã phân công"      => ("#F0F9FF", "#0369A1"),  // sky-50 / sky-700
            // Assignment statuses (sheet 3)
            "Bị từ chối"        => ("#FFF0F0", "#CC0000"),
            "Bị hủy"            => ("#F5F5F5", "#616161"),
            // Attendance statuses (sheet 4)
            "Đã check-out"      => ("#E8F5E9", "#2E7D32"),  // Xanh lá
            "Thiếu check-out"   => ("#FFF8E1", "#B36B00"),  // Vàng cam
            "Chưa check-in"     => ("#FFF0F0", "#CC0000"),  // Đỏ nhạt
            _                   => (null, null)
        };

        if (style.Item1 == null) return;

        cell.Style.Fill.BackgroundColor = XLColor.FromHtml(style.Item1);
        cell.Style.Font.FontColor = XLColor.FromHtml(style.Item2!);
        cell.Style.Font.Bold = true;
        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    }

    private static void UpdateRequestSummaryTable(IXLWorksheet worksheet, IReadOnlyList<List<object?>> rows)
    {
        var statusCounts = rows
            .Select(x => x.Count > 8 ? x[8]?.ToString() : null)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .GroupBy(x => x!)
            .ToDictionary(g => g.Key, g => g.Count());

        var total = rows.Count;
        var usedRange = worksheet.RangeUsed();
        if (usedRange == null)
        {
            return;
        }

        IXLCell? totalLabelCell = null;
        IXLCell? headerStatusCell = null;
        IXLCell? headerCountCell = null;
        IXLCell? headerPercentCell = null;
        var statusLabelCells = new Dictionary<string, IXLCell>(StringComparer.OrdinalIgnoreCase);

        foreach (var cell in usedRange.Cells())
        {
            var text = cell.GetString().Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            if (text.Contains("TỔNG KẾT YÊU CẦU", StringComparison.OrdinalIgnoreCase))
            {
                totalLabelCell = cell;
            }
            else if (text.Equals("TRẠNG THÁI", StringComparison.OrdinalIgnoreCase))
            {
                headerStatusCell = cell;
            }
            else if (text.Equals("SỐ LƯỢNG", StringComparison.OrdinalIgnoreCase))
            {
                headerCountCell = cell;
            }
            else if (text.StartsWith("TỶ LỆ", StringComparison.OrdinalIgnoreCase))
            {
                headerPercentCell = cell;
            }
            else if (RequestStatusDisplayNames.Contains(text))
            {
                statusLabelCells[text] = cell;
            }
        }

        if (headerCountCell == null || headerPercentCell == null)
        {
            return;
        }

        var countCol = headerCountCell.Address.ColumnNumber;
        var percentCol = headerPercentCell.Address.ColumnNumber;

        foreach (var status in RequestStatusDisplayNames)
        {
            if (!statusLabelCells.TryGetValue(status, out var statusCell))
            {
                continue;
            }

            var row = statusCell.Address.RowNumber;
            var count = statusCounts.GetValueOrDefault(status, 0);
            var percent = total == 0 ? 0 : Math.Round((double)count * 100 / total, 2);

            var countCell = worksheet.Cell(row, countCol);
            var percentCell = worksheet.Cell(row, percentCol);

            countCell.Value = count;
            percentCell.Value = $"{percent:0.##}%";
        }

        if (totalLabelCell != null)
        {
            var totalRow = totalLabelCell.Address.RowNumber;
            worksheet.Cell(totalRow, countCol).Value = total;
            worksheet.Cell(totalRow, percentCol).Value = total == 0 ? "0%" : "100%";
        }
    }

    private static bool IsImageUrl(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        if (!value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return false;

        var lower = value.ToLowerInvariant();
        return lower.Contains("/image") || lower.Contains("/upload") || lower.Contains("/img") ||
               lower.EndsWith(".jpg") || lower.EndsWith(".jpeg") ||
               lower.EndsWith(".png") || lower.EndsWith(".webp") ||
               lower.EndsWith(".gif") || lower.Contains("cloudinary") ||
               lower.Contains("firebasestorage");
    }

    private static void SetCellValue(IXLCell cell, object? value)
    {
        if (value == null)
        {
            cell.Clear(XLClearOptions.Contents);
            return;
        }

        switch (value)
        {
            case DateTime dateTimeValue:
                cell.Value = dateTimeValue;
                break;
            case DateOnly dateOnlyValue:
                cell.Value = dateOnlyValue.ToDateTime(TimeOnly.MinValue);
                break;
            case TimeOnly timeOnlyValue:
                cell.Value = timeOnlyValue.ToString("HH:mm:ss");
                break;
            case bool boolValue:
                cell.Value = boolValue;
                break;
            case int intValue:
                cell.Value = intValue;
                break;
            case long longValue:
                cell.Value = longValue;
                break;
            case short shortValue:
                cell.Value = shortValue;
                break;
            case decimal decimalValue:
                cell.Value = decimalValue;
                break;
            case double doubleValue:
                cell.Value = doubleValue;
                break;
            case float floatValue:
                cell.Value = floatValue;
                break;
            case string stringValue:
                if (IsImageUrl(stringValue))
                {
                    cell.Value = "Xem ảnh";
                    cell.SetHyperlink(new XLHyperlink(stringValue));
                    cell.Style.Font.FontColor     = XLColor.FromHtml("#1565C0");
                    cell.Style.Font.Underline     = XLFontUnderlineValues.Single;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                }
                else
                {
                    cell.Value = stringValue;
                }
                break;
            default:
                cell.Value = value.ToString();
                break;
        }
    }

    private static int GetFooterStartRow(IXLWorksheet worksheet, int dataStartRow)
    {
        // Tìm row đầu tiên sau dataStartRow có chứa text "TỔNG KẾT" → đó là footer
        var usedRange = worksheet.RangeUsed();
        if (usedRange != null)
        {
            var lastRow = usedRange.LastRow().RowNumber();
            for (var r = dataStartRow + 1; r <= lastRow; r++)
            {
                var row = worksheet.Row(r);
                foreach (var cell in row.CellsUsed())
                {
                    if (cell.GetString().Contains("TỔNG KẾT", StringComparison.OrdinalIgnoreCase))
                        return r;
                }
            }
        }

        // Fallback: merged range bắt đầu từ cột 1
        var footerRow = worksheet.MergedRanges
            .Where(x => x.RangeAddress.FirstAddress.ColumnNumber == 1
                     && x.RangeAddress.FirstAddress.RowNumber > dataStartRow)
            .Select(x => x.RangeAddress.FirstAddress.RowNumber)
            .DefaultIfEmpty(dataStartRow + 100)
            .Min();

        return footerRow;
    }

    private static void RemoveUnselectedSheets(XLWorkbook workbook, IReadOnlyCollection<int> selectedSheetTypes)
    {
        var selectedSheetNames = selectedSheetTypes
            .Where(SheetTypeMap.ContainsKey)
            .Select(x => SheetTypeMap[x])
            .ToHashSet();

        var allNames = workbook.Worksheets.Select(x => x.Name).ToList();
        foreach (var sheetName in allNames.Where(x => !selectedSheetNames.Contains(x)))
        {
            workbook.Worksheet(sheetName).Delete();
        }
    }

    private static void UpdateSessionSummaryTable(IXLWorksheet worksheet, IReadOnlyList<List<object?>> rows)
    {
        // TRẠNG THÁI ở index 9 (0-based) trong QuerySessionRowsAsync
        var statusCounts = rows
            .Select(x => x.Count > 9 ? x[9]?.ToString() : null)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .GroupBy(x => x!)
            .ToDictionary(g => g.Key, g => g.Count());

        var total = rows.Count;
        var usedRange = worksheet.RangeUsed();
        if (usedRange == null) return;

        IXLCell? totalLabelCell = null;
        IXLCell? headerCountCell = null;
        IXLCell? headerPercentCell = null;
        var statusLabelCells = new Dictionary<string, IXLCell>(StringComparer.OrdinalIgnoreCase);

        foreach (var cell in usedRange.Cells())
        {
            var text = cell.GetString().Trim();
            if (string.IsNullOrWhiteSpace(text)) continue;

            if (text.Contains("TỔNG KẾT BUỔI TỔ CHỨC", StringComparison.OrdinalIgnoreCase))
                totalLabelCell = cell;
            else if (text.Equals("SỐ LƯỢNG", StringComparison.OrdinalIgnoreCase))
                headerCountCell = cell;
            else if (text.StartsWith("TỶ LỆ", StringComparison.OrdinalIgnoreCase))
                headerPercentCell = cell;
            else if (SessionStatusDisplayNames.Contains(text))
                statusLabelCells[text] = cell;
        }

        if (headerCountCell == null || headerPercentCell == null) return;

        var countCol = headerCountCell.Address.ColumnNumber;
        var percentCol = headerPercentCell.Address.ColumnNumber;

        foreach (var status in SessionStatusDisplayNames)
        {
            if (!statusLabelCells.TryGetValue(status, out var statusCell)) continue;

            var row = statusCell.Address.RowNumber;
            var count = statusCounts.GetValueOrDefault(status, 0);
            var percent = total == 0 ? 0 : Math.Round((double)count * 100 / total, 2);

            worksheet.Cell(row, countCol).Value = count;
            worksheet.Cell(row, percentCol).Value = $"{percent:0.##}%";
        }

        if (totalLabelCell != null)
        {
            var totalRow = totalLabelCell.Address.RowNumber;
            worksheet.Cell(totalRow, countCol).Value = total;
            worksheet.Cell(totalRow, percentCol).Value = total == 0 ? "0%" : "100%";
        }
    }

    private static readonly HashSet<string> SessionStatusDisplayNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Chờ duyệt",
        "Đã duyệt",
        "Từ chối",
        "Đã phân công",
        "Từ chối phân công",
        "Duyệt phân công",
        "Huỷ",
        "Đang diễn ra",
        "Hoàn thành"
    };

    private static void MergeAssignmentGroupCells(IXLWorksheet worksheet, IReadOnlyList<List<object?>> rows)
    {
        // Các cột merge theo nhóm REQ + SessionNo (0-based):
        // BUỔI(1), CHỦ ĐỀ(2), THỜI GIAN BẮT ĐẦU(3), THỜI GIAN KẾT THÚC(4),
        // TRẠNG THÁI BUỔI(5), SỐ GV(6), SỐ TG(7), SỐ NHÓM(8), TÊN NHÓM(9)
        var mergeBySession = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 };

        const int dataStartRow = 9;

        // --- Pass 1: merge theo nhóm REQ + SessionNo ---
        var i = 0;
        while (i < rows.Count)
        {
            var key = $"{rows[i][0]}||{rows[i][1]}";
            var j = i + 1;
            while (j < rows.Count && $"{rows[j][0]}||{rows[j][1]}" == key)
                j++;

            if (j - i > 1)
            {
                var firstRow = dataStartRow + i;
                var lastRow  = dataStartRow + j - 1;
                foreach (var col in mergeBySession)
                {
                    var range = worksheet.Range(firstRow, col + 1, lastRow, col + 1);
                    range.Merge();
                    range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    range.Style.Alignment.WrapText = false;
                }
            }

            i = j;
        }

        // --- Pass 2: merge MÃ YÊU CẦU (col 0) theo nhóm REQ ---
        i = 0;
        while (i < rows.Count)
        {
            var reqCode = rows[i][0]?.ToString();
            var j = i + 1;
            while (j < rows.Count && rows[j][0]?.ToString() == reqCode)
                j++;

            if (j - i > 1)
            {
                var firstRow = dataStartRow + i;
                var lastRow  = dataStartRow + j - 1;
                var range = worksheet.Range(firstRow, 1, lastRow, 1);
                range.Merge();
                range.Style.Alignment.Vertical   = XLAlignmentVerticalValues.Center;
                range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                range.Style.Alignment.WrapText   = false;
            }

            i = j;
        }
    }

    private static void UpdateAssignmentSummaryTable(IXLWorksheet worksheet, IReadOnlyList<List<object?>> rows)
    {
        // TRẠNG THÁI PHÂN CÔNG ở index 13 (0-based) trong QueryAssignmentRowsAsync
        var statusCounts = rows
            .Select(x => x.Count > 13 ? x[13]?.ToString() : null)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .GroupBy(x => x!)
            .ToDictionary(g => g.Key, g => g.Count());

        var total = rows.Count;
        var usedRange = worksheet.RangeUsed();
        if (usedRange == null) return;

        IXLCell? totalLabelCell = null;
        IXLCell? headerCountCell = null;
        IXLCell? headerPercentCell = null;
        var statusLabelCells = new Dictionary<string, IXLCell>(StringComparer.OrdinalIgnoreCase);

        foreach (var cell in usedRange.Cells())
        {
            var text = cell.GetString().Trim();
            if (string.IsNullOrWhiteSpace(text)) continue;

            if (text.Contains("TỔNG KẾT PHÂN CÔNG", StringComparison.OrdinalIgnoreCase))
                totalLabelCell = cell;
            else if (text.Equals("SỐ LƯỢNG", StringComparison.OrdinalIgnoreCase))
                headerCountCell = cell;
            else if (text.StartsWith("TỶ LỆ", StringComparison.OrdinalIgnoreCase))
                headerPercentCell = cell;
            else if (AssignmentStatusDisplayNames.Contains(text))
                statusLabelCells[text] = cell;
        }

        if (headerCountCell == null || headerPercentCell == null) return;

        var countCol   = headerCountCell.Address.ColumnNumber;
        var percentCol = headerPercentCell.Address.ColumnNumber;

        foreach (var status in AssignmentStatusDisplayNames)
        {
            if (!statusLabelCells.TryGetValue(status, out var statusCell)) continue;

            var row     = statusCell.Address.RowNumber;
            var count   = statusCounts.GetValueOrDefault(status, 0);
            var percent = total == 0 ? 0 : Math.Round((double)count * 100 / total, 2);

            var countCell   = worksheet.Cell(row, countCol);
            var percentCell = worksheet.Cell(row, percentCol);

            countCell.Value   = count;
            percentCell.Value = $"{percent:0.##}%";

            foreach (var c in new[] { countCell, percentCell })
            {
                c.Style.Font.FontColor       = XLColor.FromHtml("#000000");
                c.Style.Font.Bold            = false;
                c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }
        }

        if (totalLabelCell != null)
        {
            var totalRow = totalLabelCell.Address.RowNumber;
            worksheet.Cell(totalRow, countCol).Value   = total;
            worksheet.Cell(totalRow, percentCol).Value = total == 0 ? "0%" : "100%";
        }
    }

    private static readonly HashSet<string> AssignmentStatusDisplayNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Chờ phân công",
        "Đã duyệt",
        "Bị từ chối",
        "Bị hủy"
    };

    private static void MergeSessionRequestCodeCells(IXLWorksheet worksheet, IReadOnlyList<List<object?>> rows)
    {
        // Chỉ merge cột MÃ YÊU CẦU (col 1, index 0) khi cùng RequestCode
        const int dataStartRow = 9;
        const int reqCodeExcelCol = 1;

        var i = 0;
        while (i < rows.Count)
        {
            var currentCode = rows[i][0]?.ToString();
            var j = i + 1;
            while (j < rows.Count && rows[j][0]?.ToString() == currentCode)
                j++;

            if (j - i > 1)
            {
                var firstRow = dataStartRow + i;
                var lastRow  = dataStartRow + j - 1;
                var range = worksheet.Range(firstRow, reqCodeExcelCol, lastRow, reqCodeExcelCol);
                range.Merge();
                range.Style.Alignment.Vertical   = XLAlignmentVerticalValues.Center;
                range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                range.Style.Alignment.WrapText   = false;
            }

            i = j;
        }
    }

    private static void ApplyAttendanceRowColor(IXLWorksheet worksheet, int rowNum, int colCount, string status)
    {
        var (bg, fg) = status switch
        {
            "Đã check-out"    => ("#E8F5E9", "#2E7D32"),
            "Thiếu check-out" => ("#FFF8E1", "#B36B00"),
            "Đã check-in"     => ("#E8F4FD", "#1565C0"),
            "Thiếu check-in"  => ("#FFF0F0", "#CC0000"),
            _                 => ((string?)null, (string?)null)
        };

        if (bg == null) return;

        for (var col = 1; col <= colCount; col++)
        {
            var cell = worksheet.Cell(rowNum, col);
            // Không ghi đè ô đã merge (MÃ YÊU CẦU, BUỔI)
            if (cell.IsMerged() && cell.Address != cell.MergedRange()?.FirstCell().Address)
                continue;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml(bg);
            cell.Style.Font.FontColor       = XLColor.FromHtml(fg!);
        }
    }

    private static void MergeAttendanceGroupCells(IXLWorksheet worksheet, IReadOnlyList<List<object?>> rows)
    {
        const int dataStartRow = 9;

        // Pass 1: merge BUỔI (col 1) theo nhóm REQ + SessionNo
        var i = 0;
        while (i < rows.Count)
        {
            var key = $"{rows[i][0]}||{rows[i][1]}";
            var j = i + 1;
            while (j < rows.Count && $"{rows[j][0]}||{rows[j][1]}" == key)
                j++;

            if (j - i > 1)
            {
                var range = worksheet.Range(dataStartRow + i, 2, dataStartRow + j - 1, 2);
                range.Merge();
                range.Style.Alignment.Vertical   = XLAlignmentVerticalValues.Center;
                range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                range.Style.Alignment.WrapText   = false;
            }

            i = j;
        }

        // Pass 2: merge MÃ YÊU CẦU (col 1) theo nhóm REQ
        i = 0;
        while (i < rows.Count)
        {
            var reqCode = rows[i][0]?.ToString();
            var j = i + 1;
            while (j < rows.Count && rows[j][0]?.ToString() == reqCode)
                j++;

            if (j - i > 1)
            {
                var range = worksheet.Range(dataStartRow + i, 1, dataStartRow + j - 1, 1);
                range.Merge();
                range.Style.Alignment.Vertical   = XLAlignmentVerticalValues.Center;
                range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                range.Style.Alignment.WrapText   = false;
            }

            i = j;
        }
    }

    private static void UpdateAttendanceSummaryTable(IXLWorksheet worksheet, IReadOnlyList<List<object?>> rows)
    {
        // Tính trạng thái từ checkin(index 5) / checkout(index 6)
        // Nếu là string → thiếu; nếu là DateTime → có
        var statusCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Đã check-in"]     = 0,
            ["Thiếu check-in"]  = 0,
            ["Đã check-out"]    = 0,
            ["Thiếu check-out"] = 0
        };

        foreach (var row in rows)
        {
            var checkinVal  = row.Count > 5 ? row[5] : null;
            var checkoutVal = row.Count > 6 ? row[6] : null;

            var hasCheckin  = checkinVal  is DateTime;
            var hasCheckout = checkoutVal is DateTime;

            if (!hasCheckin)
                statusCounts["Thiếu check-in"]++;
            else
                statusCounts["Đã check-in"]++;

            if (hasCheckin && hasCheckout)
                statusCounts["Đã check-out"]++;
            else if (hasCheckin && !hasCheckout)
                statusCounts["Thiếu check-out"]++;
        }

        var total = rows.Count;
        var usedRange = worksheet.RangeUsed();
        if (usedRange == null) return;

        IXLCell? totalLabelCell = null;
        IXLCell? headerCountCell = null;
        IXLCell? headerPercentCell = null;
        var statusLabelCells = new Dictionary<string, IXLCell>(StringComparer.OrdinalIgnoreCase);

        foreach (var cell in usedRange.Cells())
        {
            var text = cell.GetString().Trim();
            if (string.IsNullOrWhiteSpace(text)) continue;

            if (text.Contains("TỔNG KẾT ĐIỂM DANH", StringComparison.OrdinalIgnoreCase))
                totalLabelCell = cell;
            else if (text.Equals("SỐ LƯỢNG", StringComparison.OrdinalIgnoreCase))
                headerCountCell = cell;
            else if (text.StartsWith("TỶ LỆ", StringComparison.OrdinalIgnoreCase))
                headerPercentCell = cell;
            else if (AttendanceStatusDisplayNames.Contains(text))
                statusLabelCells[text] = cell;
        }

        if (headerCountCell == null || headerPercentCell == null) return;

        var countCol   = headerCountCell.Address.ColumnNumber;
        var percentCol = headerPercentCell.Address.ColumnNumber;

        foreach (var status in AttendanceStatusDisplayNames)
        {
            if (!statusLabelCells.TryGetValue(status, out var statusCell)) continue;

            var row     = statusCell.Address.RowNumber;
            var count   = statusCounts.GetValueOrDefault(status, 0);
            var percent = total == 0 ? 0 : Math.Round((double)count * 100 / total, 2);

            var countCell   = worksheet.Cell(row, countCol);
            var percentCell = worksheet.Cell(row, percentCol);

            countCell.Value   = count;
            percentCell.Value = $"{percent:0.##}%";

            foreach (var c in new[] { countCell, percentCell })
            {
                c.Style.Font.FontColor       = XLColor.FromHtml("#000000");
                c.Style.Font.Bold            = false;
                c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }
        }

        if (totalLabelCell != null)
        {
            var totalRow = totalLabelCell.Address.RowNumber;
            worksheet.Cell(totalRow, countCol).Value   = total;
            worksheet.Cell(totalRow, percentCol).Value = total == 0 ? "0%" : "100%";
        }
    }

    private static readonly HashSet<string> AttendanceStatusDisplayNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Đã check-in",
        "Thiếu check-in",
        "Đã check-out",
        "Thiếu check-out"
    };

    private static void MergeTaskGroupCells(IXLWorksheet worksheet, IReadOnlyList<List<object?>> rows)
    {
        const int dataStartRow = 9;

        // Pass 1: merge BUỔI (col 2) theo nhóm REQ + SessionNo
        var i = 0;
        while (i < rows.Count)
        {
            var key = $"{rows[i][0]}||{rows[i][1]}";
            var j = i + 1;
            while (j < rows.Count && $"{rows[j][0]}||{rows[j][1]}" == key)
                j++;

            if (j - i > 1)
            {
                var range = worksheet.Range(dataStartRow + i, 2, dataStartRow + j - 1, 2);
                range.Merge();
                range.Style.Alignment.Vertical   = XLAlignmentVerticalValues.Center;
                range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                range.Style.Alignment.WrapText   = false;
            }

            i = j;
        }

        // Pass 2: merge MÃ YÊU CẦU (col 1) theo nhóm REQ
        i = 0;
        while (i < rows.Count)
        {
            var reqCode = rows[i][0]?.ToString();
            var j = i + 1;
            while (j < rows.Count && rows[j][0]?.ToString() == reqCode)
                j++;

            if (j - i > 1)
            {
                var range = worksheet.Range(dataStartRow + i, 1, dataStartRow + j - 1, 1);
                range.Merge();
                range.Style.Alignment.Vertical   = XLAlignmentVerticalValues.Center;
                range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                range.Style.Alignment.WrapText   = false;
            }

            i = j;
        }
    }

    private static void UpdateTaskSummaryTable(IXLWorksheet worksheet, IReadOnlyList<List<object?>> rows)
    {
        var total = rows.Count;
        var withExpense    = rows.Count(r => r.Count > 10 && r[10] != null);
        var withoutExpense = total - withExpense;

        // Expense status counts (index 13)
        var expenseStatusCounts = rows
            .Where(r => r.Count > 13 && r[13] != null)
            .GroupBy(r => r[13]!.ToString()!)
            .ToDictionary(g => g.Key, g => g.Count());

        var usedRange = worksheet.RangeUsed();
        if (usedRange == null) return;

        // Tìm các ô label
        IXLCell? totalTaskCell = null;
        IXLCell? totalExpenseCell = null;
        var taskTypeCells   = new Dictionary<string, IXLCell>(StringComparer.OrdinalIgnoreCase);
        var expenseStatusCells = new Dictionary<string, IXLCell>(StringComparer.OrdinalIgnoreCase);
        var countCells      = new List<IXLCell>();
        var percentCells    = new List<IXLCell>();

        foreach (var cell in usedRange.Cells())
        {
            var text = cell.GetString().Trim();
            if (string.IsNullOrWhiteSpace(text)) continue;

            if (text.Contains("TỔNG KẾT CÔNG VIỆC", StringComparison.OrdinalIgnoreCase))
                totalTaskCell = cell;
            else if (text.Contains("TRẠNG THÁI DUYỆT KHOẢN CHI", StringComparison.OrdinalIgnoreCase))
                totalExpenseCell = cell;
            else if (text.Equals("Có chi phí", StringComparison.OrdinalIgnoreCase))
                taskTypeCells["Có chi phí"] = cell;
            else if (text.Equals("Không chi phí", StringComparison.OrdinalIgnoreCase))
                taskTypeCells["Không chi phí"] = cell;
            else if (text.Equals("Chờ duyệt", StringComparison.OrdinalIgnoreCase))
                expenseStatusCells["Chờ duyệt"] = cell;
            else if (text.Equals("Đã duyệt", StringComparison.OrdinalIgnoreCase))
                expenseStatusCells["Đã duyệt"] = cell;
            else if (text.Equals("Từ chối", StringComparison.OrdinalIgnoreCase))
                expenseStatusCells["Từ chối"] = cell;
            else if (text.Equals("SỐ LƯỢNG", StringComparison.OrdinalIgnoreCase))
                countCells.Add(cell);
            else if (text.StartsWith("TỶ LỆ", StringComparison.OrdinalIgnoreCase))
                percentCells.Add(cell);
        }

        // Tìm 2 bảng riêng biệt dựa theo cột
        // Bảng LOẠI CÔNG VIỆC (trái) và TRẠNG THÁI DUYỆT (phải)
        var taskCountCol    = countCells.OrderBy(c => c.Address.ColumnNumber).FirstOrDefault()?.Address.ColumnNumber ?? 0;
        var taskPercentCol  = percentCells.OrderBy(c => c.Address.ColumnNumber).FirstOrDefault()?.Address.ColumnNumber ?? 0;
        var expCountCol     = countCells.OrderByDescending(c => c.Address.ColumnNumber).FirstOrDefault()?.Address.ColumnNumber ?? 0;
        var expPercentCol   = percentCells.OrderByDescending(c => c.Address.ColumnNumber).FirstOrDefault()?.Address.ColumnNumber ?? 0;

        void FillCell(IXLCell c, object val)
        {
            c.Value = val is string s ? XLCellValue.FromObject(s) : XLCellValue.FromObject(val);
            c.Style.Fill.BackgroundColor = XLColor.NoColor;
            c.Style.Font.FontColor       = XLColor.FromHtml("#000000");
            c.Style.Font.Bold            = false;
            c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        // Tổng công việc
        if (totalTaskCell != null && taskCountCol > 0)
        {
            FillCell(worksheet.Cell(totalTaskCell.Address.RowNumber, taskCountCol), total);
            if (taskPercentCol > 0)
                FillCell(worksheet.Cell(totalTaskCell.Address.RowNumber, taskPercentCol), "100%");
        }

        // Loại công việc
        if (taskTypeCells.TryGetValue("Có chi phí", out var cvCell) && taskCountCol > 0)
        {
            var pct = total == 0 ? 0 : Math.Round((double)withExpense * 100 / total, 2);
            FillCell(worksheet.Cell(cvCell.Address.RowNumber, taskCountCol), withExpense);
            if (taskPercentCol > 0)
                FillCell(worksheet.Cell(cvCell.Address.RowNumber, taskPercentCol), $"{pct:0.##}%");
        }
        if (taskTypeCells.TryGetValue("Không chi phí", out var kcvCell) && taskCountCol > 0)
        {
            var pct = total == 0 ? 0 : Math.Round((double)withoutExpense * 100 / total, 2);
            FillCell(worksheet.Cell(kcvCell.Address.RowNumber, taskCountCol), withoutExpense);
            if (taskPercentCol > 0)
                FillCell(worksheet.Cell(kcvCell.Address.RowNumber, taskPercentCol), $"{pct:0.##}%");
        }

        // Tổng expense
        var expTotal = expenseStatusCounts.Values.Sum();
        if (totalExpenseCell != null && expCountCol > 0)
        {
            FillCell(worksheet.Cell(totalExpenseCell.Address.RowNumber, expCountCol), expTotal);
            if (expPercentCol > 0)
                FillCell(worksheet.Cell(totalExpenseCell.Address.RowNumber, expPercentCol), expTotal == 0 ? "0%" : "100%");
        }

        // Trạng thái expense
        foreach (var (status, labelCell) in expenseStatusCells)
        {
            if (expCountCol <= 0) continue;
            var count = expenseStatusCounts.GetValueOrDefault(status, 0);
            var pct   = expTotal == 0 ? 0 : Math.Round((double)count * 100 / expTotal, 2);
            FillCell(worksheet.Cell(labelCell.Address.RowNumber, expCountCol), count);
            if (expPercentCol > 0)
                FillCell(worksheet.Cell(labelCell.Address.RowNumber, expPercentCol), $"{pct:0.##}%");
        }
    }

    private static void UpdateContributionSummaryTable(IXLWorksheet worksheet, IReadOnlyList<List<object?>> rows)
    {
        // rows: col 0=TÊN TV, col 3=SỐ TIỀN (string formatted), col 4=QUỸ TIẾP NHẬN
        var totalTx = rows.Count;

        // Parse amount từ string "#,##0" về decimal
        decimal ParseAmount(object? val)
        {
            if (val == null) return 0;
            var s = val.ToString()!.Replace(",", "").Replace(".", "");
            return decimal.TryParse(s, out var d) ? d : 0;
        }

        var totalAmount = rows.Sum(r => ParseAmount(r.Count > 3 ? r[3] : null));
        var avgAmount   = totalTx == 0 ? 0 : Math.Round(totalAmount / totalTx, 0);

        // Phân bổ theo quỹ
        var byWallet = rows
            .GroupBy(r => r.Count > 4 ? r[4]?.ToString() ?? "" : "")
            .Where(g => !string.IsNullOrWhiteSpace(g.Key))
            .Select(g => (WalletName: g.Key, Total: g.Sum(r => ParseAmount(r.Count > 3 ? r[3] : null))))
            .OrderByDescending(x => x.Total)
            .ToList();

        // Top đóng góp theo thành viên
        var topContributors = rows
            .GroupBy(r => r.Count > 0 ? r[0]?.ToString() ?? "" : "")
            .Where(g => !string.IsNullOrWhiteSpace(g.Key))
            .Select(g => (Name: g.Key, Total: g.Sum(r => ParseAmount(r.Count > 3 ? r[3] : null))))
            .OrderByDescending(x => x.Total)
            .ToList();

        var usedRange = worksheet.RangeUsed();
        if (usedRange == null) return;

        // Tìm các ô label
        IXLCell? totalTxCell = null, totalAmtCell = null, avgCell = null;
        IXLCell? walletHeaderCell = null, topHeaderCell = null;
        IXLCell? phanBoTotalCell = null;

        foreach (var cell in usedRange.Cells())
        {
            var text = cell.GetString().Trim();
            if (string.IsNullOrWhiteSpace(text)) continue;

            if (text.Contains("Tổng số giao dịch đóng góp", StringComparison.OrdinalIgnoreCase))
                totalTxCell = cell;
            else if (text.Contains("Tổng số tiền", StringComparison.OrdinalIgnoreCase))
                totalAmtCell = cell;
            else if (text.Contains("Trung bình / giao dịch", StringComparison.OrdinalIgnoreCase))
                avgCell = cell;
            else if (text.Contains("PHÂN BỔ THEO QUỸ", StringComparison.OrdinalIgnoreCase))
                phanBoTotalCell = cell;
            else if (text.Equals("QUỸ TIẾP NHẬN", StringComparison.OrdinalIgnoreCase))
                walletHeaderCell = cell;
            else if (text.Contains("TOP ĐÓNG GÓP", StringComparison.OrdinalIgnoreCase))
                topHeaderCell = cell;
        }

        void FillVal(IXLCell? c, object val)
        {
            if (c == null) return;
            c.Value = val is string s ? XLCellValue.FromObject(s) : XLCellValue.FromObject(val);
            c.Style.Font.FontColor       = XLColor.FromHtml("#000000");
            c.Style.Font.Bold            = false;
        }

        // Tìm cột giá trị: scan sang phải từ label, lấy ô đầu tiên ngoài merged range của label
        int FindValueCol(IXLCell? labelCell)
        {
            if (labelCell == null) return 0;
            var labelCol = labelCell.Address.ColumnNumber;
            var labelRow = labelCell.Address.RowNumber;
            for (var c = labelCol + 1; c <= labelCol + 10; c++)
            {
                var candidate = worksheet.Cell(labelRow, c);
                if (candidate.IsMerged())
                {
                    var firstCell = candidate.MergedRange()?.FirstCell();
                    if (firstCell?.Address.ColumnNumber == labelCol) continue;
                }
                return c;
            }
            return labelCol + 1;
        }

        // Điền tổng kết chính
        if (totalTxCell != null)
            FillVal(worksheet.Cell(totalTxCell.Address.RowNumber, FindValueCol(totalTxCell)), totalTx);
        if (totalAmtCell != null)
            FillVal(worksheet.Cell(totalAmtCell.Address.RowNumber, FindValueCol(totalAmtCell)), totalAmount.ToString("#,##0"));
        if (avgCell != null)
            FillVal(worksheet.Cell(avgCell.Address.RowNumber, FindValueCol(avgCell)), avgAmount.ToString("#,##0"));

        // Phân bổ theo quỹ — tổng
        if (phanBoTotalCell != null)
        {
            var pRow = phanBoTotalCell.Address.RowNumber;
            var pCol = phanBoTotalCell.Address.ColumnNumber;
            // Tìm ô SỐ TIỀN và TỶ LỆ header trong cùng vùng
            // Điền tổng vào ô kế bên PHÂN BỔ THEO QUỸ
            worksheet.Cell(pRow, pCol + 1).Value = totalAmount.ToString("#,##0");
            worksheet.Cell(pRow, pCol + 2).Value = "100%";
        }

        // Điền từng quỹ
        if (walletHeaderCell != null)
        {
            var headerRow = walletHeaderCell.Address.RowNumber;
            var nameCol   = walletHeaderCell.Address.ColumnNumber;
            // Tìm cột SỐ TIỀN và TỶ LỆ từ header row
            var amtCol = 0; var pctCol = 0;
            for (var c = nameCol + 1; c <= nameCol + 5; c++)
            {
                var t = worksheet.Cell(headerRow, c).GetString().Trim();
                if (t.Equals("SỐ TIỀN", StringComparison.OrdinalIgnoreCase)) amtCol = c;
                else if (t.StartsWith("TỶ LỆ", StringComparison.OrdinalIgnoreCase)) pctCol = c;
            }

            for (var idx = 0; idx < byWallet.Count; idx++)
            {
                var dataRow = headerRow + 1 + idx;
                var (wName, wTotal) = byWallet[idx];
                var pct = totalAmount == 0 ? 0 : Math.Round(wTotal / totalAmount * 100, 2);

                worksheet.Cell(dataRow, nameCol).Value = wName;
                if (amtCol > 0) worksheet.Cell(dataRow, amtCol).Value = wTotal.ToString("#,##0");
                if (pctCol > 0) worksheet.Cell(dataRow, pctCol).Value = $"{pct:0.##}%";
            }
        }

        // Top đóng góp
        if (topHeaderCell != null)
        {
            var topRow = topHeaderCell.Address.RowNumber;
            var topCol = topHeaderCell.Address.ColumnNumber;

            // Tổng top
            worksheet.Cell(topRow, topCol + 1).Value = totalAmount.ToString("#,##0");

            // Tìm header TÊN THÀNH VIÊN / SỐ TIỀN
            var memberCol = topCol; var amtCol2 = 0;
            for (var r = topRow + 1; r <= topRow + 3; r++)
            {
                var t = worksheet.Cell(r, topCol).GetString().Trim();
                if (t.Equals("TÊN THÀNH VIÊN", StringComparison.OrdinalIgnoreCase))
                {
                    for (var c = topCol + 1; c <= topCol + 5; c++)
                    {
                        if (worksheet.Cell(r, c).GetString().Trim().Equals("SỐ TIỀN", StringComparison.OrdinalIgnoreCase))
                        { amtCol2 = c; break; }
                    }
                    memberCol = topCol;
                    topRow = r;
                    break;
                }
            }

            for (var idx = 0; idx < topContributors.Count; idx++)
            {
                var dataRow = topRow + 1 + idx;
                var (name, amt) = topContributors[idx];
                worksheet.Cell(dataRow, memberCol).Value = name;
                if (amtCol2 > 0) worksheet.Cell(dataRow, amtCol2).Value = amt.ToString("#,##0");
            }
        }
    }

  

    private static readonly IReadOnlyDictionary<int, string> SheetTypeMap = new Dictionary<int, string>
    {
        [1] = "YÊU CẦU TỔ CHỨC",
        [2] = "BUỔI TỔ CHỨC",
        [3] = "BẢNG PHÂN CÔNG",
        [4] = "BẢNG XÁC NHẬN THAM GIA",
        [5] = "BẢNG CÔNG VIỆC",
        [6] = "BẢNG ĐÓNG GÓP",
        [7] = "BẢNG GIAO DỊCH"
    };

    private static readonly HashSet<string> RequestStatusDisplayNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Chờ duyệt",
        "Từ chối",
        "Đã duyệt",
        "Chờ duyệt phân công",
        "Đã công bố",
        "Hoàn thành",
        "Huỷ"
    };
}

