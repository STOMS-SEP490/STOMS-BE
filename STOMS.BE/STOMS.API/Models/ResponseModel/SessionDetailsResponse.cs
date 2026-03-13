namespace STOMS.API.Models.ResponseModel;

public class UserEmailOnlyResponse
{
    public string Email { get; set; } = string.Empty;
}

public class MemberSkillLiteResponse
{
    public long SkillId { get; set; }
    public string SkillName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class MemberWithEmailAndSkillsResponse
{
    public long MemberId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public UserEmailOnlyResponse User { get; set; } = new();
    public IReadOnlyList<MemberSkillLiteResponse> MemberSkills { get; set; } = Array.Empty<MemberSkillLiteResponse>();
}

// Full assignment fields (same as AssignmentResponse), but StaffMember only contains Email + Skills.
public class AssignmentDetailsResponse
{
    public long AssignmentId { get; set; }
    public long SessionId { get; set; }
    public long? StaffMemberId { get; set; }
    public string StaffRole { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public long? AssignedByMemberId { get; set; }
    public DateTime? AssignedAt { get; set; }
    public string? Reason { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public long? ApprovedByMemberId { get; set; }

    public MemberWithEmailAndSkillsResponse? StaffMember { get; set; }
}

public class SessionDetailsResponse
{
    public long SessionId { get; set; }
    public long RequestId { get; set; }
    public int SessionNo { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    public IReadOnlyList<AssignmentDetailsResponse> Assignments { get; set; } = Array.Empty<AssignmentDetailsResponse>();
}

