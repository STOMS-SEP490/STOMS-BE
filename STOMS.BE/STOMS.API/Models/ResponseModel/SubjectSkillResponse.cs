
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class SubjectSkillResponse
{
    public long SubjectId { get; set; }

    public long SkillId { get; set; }
    public string SkillName { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public SkillResponse Skill { get; set; }

    public SubjectResponse Subject { get; set; }
}