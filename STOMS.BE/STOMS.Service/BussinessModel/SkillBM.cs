

namespace STOMS.Service.BussinessModel;

public class SkillBM
{
    public long SkillId { get; set; }

    public string SkillName { get; set; }

    public string Description { get; set; }

    public bool? IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    /// <summary>Thành viên đang gắn skill (MemberSkill.IsActive = true).</summary>
    public IReadOnlyList<SkillRelatedMemberBM> MembersWithSkill { get; set; }

    /// <summary>Môn học cần skill (SubjectSkill + Subject đều active).</summary>
    public IReadOnlyList<SkillRelatedSubjectBM> SubjectsRequiringSkill { get; set; }

    /// <summary>Sự kiện có session cần skill (EventSessionSkill + Event active).</summary>
    public IReadOnlyList<SkillRelatedEventBM> EventsRequiringSkill { get; set; }
}