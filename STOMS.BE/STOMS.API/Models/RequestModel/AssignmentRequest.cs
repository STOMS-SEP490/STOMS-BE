
namespace STOMS.API.Models.RequestModel;

public class AssignmentCreateRequest
{
    public long SessionId { get; set; }

    public long StaffMemberId { get; set; }

    public string StaffRole { get; set; }

    public string Status { get; set; }

    public long AssignedByMemberId { get; set; }

}
public class AssignmentFilterRequest
{
    public long? AssignmentId { get; set; }

    public long? SessionId { get; set; }

    public long? TeamId { get; set; }

    public long? StaffMemberId { get; set; }

    public string? StaffRole { get; set; }

    public string? Status { get; set; }

    public long? AssignedByMemberId { get; set; }

    public DateTime? AssignedAt { get; set; }

    public string? Reason { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class AssignmentUpdateRequest
{

    public long? SessionId { get; set; }

    public long? StaffMemberId { get; set; }

    public string? StaffRole { get; set; }

    public string? Status { get; set; }

    public string? Reason { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByMemberId { get; set; }

}

public class AssignMembersRequest
{
    public List<AssignMemberItemRequest> Items { get; set; } = new();
}

public class AssignMemberItemRequest
{
    public long AssignmentId { get; set; }
    public long StaffMemberId { get; set; }
}

public class AssignmentApproveRequest
{
    /// <summary>
    /// Danh sách AssignmentId cần duyệt. Nếu để trống, API sẽ duyệt assignment theo id trên route.
    /// </summary>
    public List<long>? AssignmentIds { get; set; }
}

public class AssignmentRejectRequest
{
    public long AssignmentId { get; set; }

    public string? Reason { get; set; }
}

public class AssignmentBusyRequest
{
    public long AssignmentId { get; set; }

    public string? Reason { get; set; }
}