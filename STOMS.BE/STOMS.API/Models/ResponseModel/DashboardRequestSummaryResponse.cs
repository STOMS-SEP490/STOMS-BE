namespace STOMS.API.Models.ResponseModel
{
    public class DashboardRequestSummaryResponse
    {
        public int TotalRequests { get; set; }

        public int PendingRequests { get; set; }

        public int RejectedRequests { get; set; }

        public int ApprovedRequests { get; set; }

        public int AssigningRequests { get; set; }

        public int PublishedRequests { get; set; }

        public int CompletedRequests { get; set; }

        public int CancelledRequests { get; set; }
    }
}
