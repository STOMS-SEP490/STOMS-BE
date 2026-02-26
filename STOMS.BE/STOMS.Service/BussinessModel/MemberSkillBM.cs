namespace STOMS.Service.BussinessModel;

public class MemberSkillBM
{
    public long MemberId { get; set; }
    public long SkillId { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CreatedAt { get; set; }
    public virtual MemberBM Member { get; set; }
    public virtual SkillBM Skill { get; set; }
}
