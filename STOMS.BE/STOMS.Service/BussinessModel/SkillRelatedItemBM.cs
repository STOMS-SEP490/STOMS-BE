namespace STOMS.Service.BussinessModel;

public class SkillRelatedMemberBM
{
    public long MemberId { get; set; }
    public string FullName { get; set; }
    public string AvatarUrl { get; set; }
    public string Email { get; set; }
    public string RoleName { get; set; }
}

public class SkillRelatedSubjectBM
{
    public long SubjectId { get; set; }
    public string SubjectCode { get; set; }
    public string SubjectName { get; set; }
}

public class SkillRelatedEventBM
{
    public long EventId { get; set; }
    public string EventCode { get; set; }
    public string EventName { get; set; }
}
