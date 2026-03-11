namespace STOMS.API.Models.ResponseModel
{
    public class DashboardAttendanceHistoryItemResponse
    {
        public long AttendanceId { get; set; }

        public DateTime? CheckinAt { get; set; }

        public DateTime? CheckoutAt { get; set; }

        public string Note { get; set; }

        public MemberBorrowingResponse AttendanceByMember { get; set; }

        public SessionAttendanceResponse Session { get; set; }

        public RequestContractItemResponse Request { get; set; }
    }

    public class SessionAttendanceResponse
    {
        public long SessionId { get; set; }

        public int SessionNo { get; set; }

        public string SessionTitle { get; set; } = string.Empty;

        public DateTime StartAt { get; set; }

        public DateTime EndAt { get; set; }

        public string Location { get; set; } = string.Empty;

        public bool? IsOnline { get; set; }

        public string Status { get; set; } = string.Empty;
    }
}
