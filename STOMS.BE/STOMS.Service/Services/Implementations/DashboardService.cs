using AutoMapper;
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
}

