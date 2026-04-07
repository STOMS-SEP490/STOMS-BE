
using STOMS.Service.Common;

namespace STOMS.Service.BussinessModel;

public class AssignmentBM
{
    public long AssignmentId { get; set; }

    public long SessionId { get; set; }

    // Filter-only (Assignment entity không có cột TeamId)
    public long? TeamId { get; set; }

    public long StaffMemberId { get; set; }

    public string StaffRole { get; set; }

    public AssignmentStatus Status { get; set; }

    public long AssignedByMemberId { get; set; }

    public DateTime? AssignedAt { get; set; }

    public string Reason { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public  MemberBM ApprovedByMember { get; set; }

    public  MemberBM AssignedByMember { get; set; }

    public  SessionBM Session { get; set; }

    public  MemberBM StaffMember { get; set; }
}