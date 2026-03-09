using STOMS.Service.BussinessModel;

namespace STOMS.Service.Services.Interfaces;

public interface IDashboardService
{
    Task<DashboardUsersSummaryBM> GetUsersSummaryAsync();

    Task<IReadOnlyList<DashboardUserRoleDistributionBM>> GetUserRoleDistributionAsync();

    Task<DashboardUsersOverviewBM> GetUsersOverviewAsync();
}

