using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.BussinessModel
{
    public class DashboardSessionSummaryBM
    {
        public int TotalSessions { get; set; }

        public int PendingSessions { get; set; }

        public int ApprovedSessions { get; set; }

        public int RejectedSessions { get; set; }

        public int AssigningSessions { get; set; }

        public int AssignmentRejectedSessions { get; set; }

        public int AssignedSessions { get; set; }

        public int CancelledSessions { get; set; }

        public int OngoingSessions { get; set; }

        public int CompletedSessions { get; set; }
    }
    public class DashboardSessionRequestBM
    {
        public string? Range { get; set; }

        public DateTime? From { get; set; }

        public DateTime? To { get; set; }
    }
}
