namespace STOMS.API.Models.ResponseModel;

public class DashboardUsersOverviewResponse
{
    public DashboardUsersSummaryResponse Summary { get; set; }

    public IReadOnlyList<DashboardUserRoleDistributionResponse> RoleDistribution { get; set; }
}

public class DashboardUserRoleDistributionResponse
{
    public long RoleId { get; set; }

    public string RoleName { get; set; }

    public int UserCount { get; set; }

    public double Percentage { get; set; }
}

public class DashboardUsersSummaryResponse
{
    public DateTime Date { get; set; }

    public int TotalUsers { get; set; }

    public int ActiveUsers { get; set; }

    public int LockedUsers { get; set; }

    public int ManagerUsers { get; set; }

    public int LoggedInTodayUsers { get; set; }
}



