using STOMS.Service.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.BussinessModel
{
    public class DashboardAttendanceHistoryItemBM
    {
        public long AttendanceId { get; set; }

        public DateTime? CheckinAt { get; set; }

        public DateTime? CheckoutAt { get; set; }

        public string? Note { get; set; }

        public MemberAttendanceBM? AttendanceByMember { get; set; }

        public SessionAttendanceBM Session { get; set; }

        public RequestBM Request { get; set; }
    }

    public class MemberAttendanceBM
    {
        public long MemberId { get; set; }

        public long? UserId { get; set; }

        public string? Email { get; set; }

        public string AvatarUrl { get; set; }

        public string FullName { get; set; }

        public string Phone { get; set; }

        public TeamAttendanceBM? Team { get; set; }
    }
    public class TeamAttendanceBM
    {
        public long TeamId { get; set; }

        public string TeamName { get; set; }
    }

    public class SessionAttendanceBM
    {
        public long SessionId { get; set; }

        public int SessionNo { get; set; }

        public string SessionTitle { get; set; }

        public DateTime StartAt { get; set; }

        public DateTime EndAt { get; set; }

        public string Location { get; set; }

        public bool? IsOnline { get; set; }

        public SessionStatus Status { get; set; }
    }
}
