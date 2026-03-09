namespace STOMS.API.Models.ResponseModel;

public class DashboardUsersSummaryResponse
{
    public DateTime Date { get; set; }

    public int TotalUsers { get; set; }

    public int ActiveUsers { get; set; }

    public int LockedUsers { get; set; }

    public int ManagerUsers { get; set; }

    public int LoggedInTodayUsers { get; set; }
}

