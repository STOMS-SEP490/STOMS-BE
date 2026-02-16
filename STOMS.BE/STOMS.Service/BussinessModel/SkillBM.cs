

namespace STOMS.Service.BussinessModel;

public class SkillBM
{
    public long SkillId { get; set; }

    public string SkillName { get; set; }

    public string Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  IReadOnlyList<EventSessionSkillBM> EventSessionSkills { get; set; }

    public  IReadOnlyList<SubjectSkillBM> SubjectSkills { get; set; } 
    public  IReadOnlyList<UserSkillBM> UserSkills { get; set; }
}