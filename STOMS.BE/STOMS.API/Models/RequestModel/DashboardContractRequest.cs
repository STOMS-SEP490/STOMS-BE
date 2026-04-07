namespace STOMS.API.Models.RequestModel
{
    public class DashboardMemberContractSummaryRequest
    {
        public string? Keyword { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

        public int PageNumber { get; set; } = 1;

        public int PageSize { get; set; } = 10;
    }
}
