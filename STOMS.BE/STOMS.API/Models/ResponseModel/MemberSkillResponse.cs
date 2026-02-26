namespace STOMS.API.Models.ResponseModel;

public class MemberSkillResponse
{
    public long MemberId { get; set; }
    public long SkillId { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CreatedAt { get; set; }
    public MemberResponse Member { get; set; }
    public SkillResponse Skill { get; set; }
}
