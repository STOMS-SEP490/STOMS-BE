using STOMS.Service.Common;

namespace STOMS.API.Models.RequestModel
{
    public class MemberTeachingScheduleRequest
    {
        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }
        public string? Keyword { get; set; }
        public SessionStatus? Status { get; set; }

        public int PageNumber { get; set; } = 1;

        public int PageSize { get; set; } = 10;
    }
}
