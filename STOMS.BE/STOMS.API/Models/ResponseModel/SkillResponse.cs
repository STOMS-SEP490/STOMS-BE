

namespace STOMS.API.Models.ResponseModel;

public class SkillResponse
{
    public long SkillId { get; set; }

    public string SkillName { get; set; }

    public string Description { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public IReadOnlyList<SkillRelatedMemberResponse> MembersWithSkill { get; set; }

    public IReadOnlyList<SkillRelatedSubjectResponse> SubjectsRequiringSkill { get; set; }

    public IReadOnlyList<SkillRelatedEventResponse> EventsRequiringSkill { get; set; }
}

public class SkillRelatedMemberResponse
{
    public long MemberId { get; set; }
    public string FullName { get; set; }
    public string AvatarUrl { get; set; }
    public string Email { get; set; }
    public string RoleName { get; set; }
}

public class SkillRelatedSubjectResponse
{
    public long SubjectId { get; set; }
    public string SubjectCode { get; set; }
    public string SubjectName { get; set; }
}

public class SkillRelatedEventResponse
{
    public long EventId { get; set; }
    public string EventCode { get; set; }
    public string EventName { get; set; }
}