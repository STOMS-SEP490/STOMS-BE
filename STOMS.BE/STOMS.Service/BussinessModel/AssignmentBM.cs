
namespace STOMS.Service.BussinessModel;

public class AssignmentBM
{
    public long AssignmentId { get; set; }

    public long SessionId { get; set; }

    public long StaffMemberId { get; set; }

    public string StaffRole { get; set; }

    public string Status { get; set; }

    public long AssignedByUserId { get; set; }

    public DateTime? AssignedAt { get; set; }

    public string Reason { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByUserId { get; set; }

    public  UserBM ApprovedByUser { get; set; }

    public  UserBM AssignedByUser { get; set; }

    public  SessionBM Session { get; set; }

    public  MemberBM StaffMember { get; set; }
}