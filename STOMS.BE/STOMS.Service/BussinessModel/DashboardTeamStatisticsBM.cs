using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.BussinessModel
{
    public class DashboardTeamStatisticsBM
    {
        public long TeamId { get; set; }

        public string TeamName { get; set; } = null!;

        public int TotalMembers { get; set; }

        public int ActiveMembers { get; set; }

        public int TotalSessions { get; set; }

        public int CompletedSessions { get; set; }

        public int CanceledSessions { get; set; }

        public int UpcomingSessions { get; set; }

        public double TotalTeachingHours { get; set; }

        public double AverageTeachingHoursPerMember { get; set; }

        public double AverageSessionsPerMember { get; set; }
    }
}
