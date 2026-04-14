

namespace STOMS.Service.BussinessModel;

public  class AttendanceBM
{
    public long AttendanceId { get; set; }

    public long MemberId { get; set; }

    public long SessionId { get; set; }

    public DateTime? CheckinAt { get; set; }

    public DateTime? CheckoutAt { get; set; }

    public string Imgcheckin { get; set; }

    public string Imgcheckout { get; set; }

    public long? AttendanceByMemberId { get; set; }

    /// <summary>Filter-only: lọc theo team của nhân sự (assignment.StaffMember.TeamId).</summary>
    public long? TeamId { get; set; }

    public string Note { get; set; }

    public  MemberBM AttendanceByMember { get; set; }

    public  MemberBM Member { get; set; }

    public  SessionBM Session { get; set; }
}