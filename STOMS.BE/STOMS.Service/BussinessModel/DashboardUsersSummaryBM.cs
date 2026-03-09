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

