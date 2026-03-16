namespace STOMS.API.Models.ResponseModel
{
    public class DashboardSessionSummaryResponse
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

}
