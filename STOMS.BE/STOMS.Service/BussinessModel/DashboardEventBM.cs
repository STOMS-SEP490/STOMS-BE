using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.BussinessModel
{
    public class DashboardEventSummaryBM
    {
        public int TotalEvents { get; set; }

        public int ActiveEvents { get; set; }

        public int TotalSessions { get; set; }

        public int UpcomingEvents { get; set; }
    }

    public class DashboardEventStatusDistributionBM
    {
        public string Status { get; set; }

        public int TotalEvents { get; set; }

        public double Percent { get; set; }
    }

    public class DashboardEventSessionStatisticsBM
    {
        public int TotalEvents { get; set; }

        public int TotalEventSessions { get; set; }

        public double AverageSessionsPerEvent { get; set; }

        public int MaxSessionsPerEvent { get; set; }

        public List<DashboardEventSessionDistributionBM> SessionDistribution { get; set; } = new();
    }

    public class DashboardEventSessionDistributionBM
    {
        public string Range { get; set; } = null!;

        public int TotalEvents { get; set; }

        public double Percent { get; set; }
    }
    public class DashboardUpcomingEventBM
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
