namespace STOMS.API.Models.ResponseModel
{
    public class DashboardEventSummaryResponse
    {
        public int TotalEvents { get; set; }

        public int ActiveEvents { get; set; }

        public int TotalSessions { get; set; }

        public int UpcomingEvents { get; set; }
    }

    public class DashboardEventStatusDistributionResponse
    {
        public string Status { get; set; }

        public int TotalEvents { get; set; }

        public double Percent { get; set; }
    }

    public class DashboardEventSessionStatisticsResponse
    {
        public int TotalEvents { get; set; }

        public int TotalEventSessions { get; set; }

        public double AverageSessionsPerEvent { get; set; }

        public int MaxSessionsPerEvent { get; set; }

        public List<DashboardEventSessionDistributionResponse> SessionDistribution { get; set; } = new();
    }

    public class DashboardEventSessionDistributionResponse
    {
        public string Range { get; set; } = null!;

        public int TotalEvents { get; set; }

        public double Percent { get; set; }
    }

    public class DashboardUpcomingEventResponse
    {
        public long RequestId { get; set; }

        public DateOnly StartDate { get; set; }

        public int SessionsRequired { get; set; }

        public string RequestCode { get; set; }

        public string RequestName { get; set; }

        public string CustomerName { get; set; }

        public long EventId { get; set; }

        public string EventName { get; set; } = null!;

        public string EventCode { get; set; } = null!;

        public int DaysRemaining { get; set; }
    }
}
