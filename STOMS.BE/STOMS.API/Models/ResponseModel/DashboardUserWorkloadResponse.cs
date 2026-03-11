namespace STOMS.API.Models.ResponseModel;

public class DashboardUserWorkloadResponse
{
    public double TotalTeachingHours { get; set; }
    public double TotalTeachingHoursChangePercent { get; set; }

    public int CompletedSessions { get; set; }
    public double CompletedSessionsChangePercent { get; set; }

    public int CanceledSessions { get; set; }
    public double CanceledSessionsChangePercent { get; set; }

    public double EstimatedIncome { get; set; }
    public double EstimatedIncomeChangePercent { get; set; }
}

