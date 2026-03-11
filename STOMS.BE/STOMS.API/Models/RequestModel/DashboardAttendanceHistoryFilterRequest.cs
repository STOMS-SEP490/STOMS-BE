namespace STOMS.API.Models.RequestModel
{
    public class DashboardAttendanceHistoryFilterRequest
    {
        public string? Keyword { get; set; }

        public DateTime? From { get; set; }

        public DateTime? ToExclusive { get; set; }

        public bool? MissingCheckin { get; set; }

        public bool? MissingCheckout { get; set; }

        public int PageNumber { get; set; } = 1;

        public int PageSize { get; set; } = 10;
    }
}
