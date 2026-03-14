using STOMS.Service.Common;

namespace STOMS.API.Models.ResponseModel
{
    public class MemberTeachingScheduleResponse
    {
        // Session Info
        public long SessionId { get; set; }

        public int SessionNo { get; set; }

        public string SessionTitle { get; set; }

        public DateTime StartAt { get; set; }

        public DateTime EndAt { get; set; }

        public string Location { get; set; }

        public bool? IsOnline { get; set; }

        public string Notes { get; set; }

        public SessionStatus Status { get; set; }

        // Request Info
        public RequestScheduleItem Request { get; set; }

        // Members in session
        public List<MemberScheduleItem> Members { get; set; }
    }

    public class RequestScheduleItem
    {
        public long RequestId { get; set; }

        public string RequestCode { get; set; }

        public string RequestName { get; set; }

        public DateOnly StartDate { get; set; }

        public string Note { get; set; }

        public RequestStatus Status { get; set; }
    }

    public class MemberScheduleItem
    {
        public long MemberId { get; set; }

        public long UserId { get; set; }

        public string Email { get; set; }

        public long? TeamId { get; set; }

        public string AvatarUrl { get; set; }

        public string FullName { get; set; }

        public string Phone { get; set; }

        public string StaffRole { get; set; }

        public string TeamName { get; set; }
    }
}