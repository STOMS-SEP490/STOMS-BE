
namespace STOMS.Service.BussinessModel;

public  class SubjectSkillBM
{
    public long SubjectId { get; set; }

    public long SkillId { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  SkillBM Skill { get; set; }

    public  SubjectBM Subject { get; set; }
}