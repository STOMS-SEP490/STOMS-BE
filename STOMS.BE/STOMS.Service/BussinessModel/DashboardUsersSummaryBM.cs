namespace STOMS.Service.BussinessModel;

public class DashboardUsersSummaryBM
{
    public DateTime Date { get; set; }

    public int TotalUsers { get; set; }

    public int ActiveUsers { get; set; }

    public int LockedUsers { get; set; }

    public int ManagerUsers { get; set; }

    public int LoggedInTodayUsers { get; set; }
}

public class DashboardUserRoleDistributionBM
{
    public long RoleId { get; set; }

    public string RoleName { get; set; }

    public int UserCount { get; set; }

    public double Percentage { get; set; }
}

public class DashboardUsersOverviewBM
{
    public DashboardUsersSummaryBM Summary { get; set; }

    public IReadOnlyList<DashboardUserRoleDistributionBM> RoleDistribution { get; set; }
}

