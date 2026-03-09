using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;

namespace STOMS.Service.Services.Implementations;

public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _unitOfWork;

    public DashboardService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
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
}

