
namespace STOMS.Service.BussinessModel;

public class EventSessionSkillBM
{
    public long EventSessionId { get; set; }

    public long SkillId { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  EventSessionBM EventSession { get; set; }

    public  SkillBM Skill { get; set; }
}