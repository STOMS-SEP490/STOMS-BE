namespace STOMS.API.Models.ResponseModel;

public class EventSessionSkillResponse
{
    public long EventSessionId { get; set; }

    public long SkillId { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  EventSessionResponse EventSession { get; set; }

    public  SkillResponse Skill { get; set; }
}