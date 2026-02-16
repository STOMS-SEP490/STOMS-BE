

namespace STOMS.API.Models.ResponseModel;

public class SkillResponse
{
    public long SkillId { get; set; }

    public string SkillName { get; set; }

    public string Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    public IReadOnlyList<EventSessionSkillResponse> EventSessionSkills { get; set; }

    public IReadOnlyList<SubjectSkillResponse> SubjectSkills { get; set; }

    public IReadOnlyList<UserSkillResponse> UserSkills { get; set; }
}