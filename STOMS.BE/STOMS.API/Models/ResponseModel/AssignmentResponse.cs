
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class AssignmentResponse
{
    public long AssignmentId { get; set; }

    public long SessionId { get; set; }

    public long StaffMemberId { get; set; }

    public string StaffRole { get; set; }

    public string Status { get; set; }

    public long AssignedByMemberId { get; set; }

    public DateTime? AssignedAt { get; set; }

    public string Reason { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public SessionResponse Session { get; set; }

    public MemberResponse StaffMember { get; set; }
}