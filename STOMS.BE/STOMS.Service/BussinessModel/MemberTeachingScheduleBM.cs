using STOMS.Service.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.BussinessModel
{
    public class MemberTeachingScheduleBM
    {
        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

        public string? Keyword { get; set; }
        public List<string>? Status { get; set; }
        public int PageNumber { get; set; }

        public int PageSize { get; set; }
    }

    public class MemberTeachingScheduleBMResponse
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
        public RequestScheduleBM Request { get; set; }

        // Members in session
        public List<MemberScheduleBM> Members { get; set; }
    }

    public class RequestScheduleBM
    {
        public long RequestId { get; set; }

        public string RequestCode { get; set; }

        public string RequestName { get; set; }

        public DateOnly StartDate { get; set; }

        public string Note { get; set; }

        public RequestStatus Status { get; set; }
    }

    public class MemberScheduleBM
    {
        public long MemberId { get; set; }

        public long? UserId { get; set; }

        public string? Email { get; set; }

        public long? TeamId { get; set; }

        public string AvatarUrl { get; set; }

        public string FullName { get; set; }

        public string Phone { get; set; }

        public string StaffRole { get; set; }

        public string TeamName { get; set; }
    }
}
