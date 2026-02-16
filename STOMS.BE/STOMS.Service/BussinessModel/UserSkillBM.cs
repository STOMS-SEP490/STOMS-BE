
namespace STOMS.Service.BussinessModel;

public class UserSkillBM
{
    public long UserId { get; set; }

    public long SkillId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  SkillBM Skill { get; set; }

    public  UserBM User { get; set; }
}