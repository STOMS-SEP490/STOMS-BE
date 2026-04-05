
namespace STOMS.Service.BussinessModel;

public  class SubjectBM
{
    public long SubjectId { get; set; }

    public string SubjectCode { get; set; }

    public string SubjectName { get; set; }

    public bool? IsActive { get; set; }

    public string Description { get; set; }

    public long? TopicId { get; set; }

    public TimeSpan Duration { get; set; }

    public int NumberOfSession { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public  IReadOnlyList<CourseSubjectBM> CourseSubjects { get; set; } 

    public  IReadOnlyList<RequestBM> Requests { get; set; } 

    public  IReadOnlyList<SubjectSessionBM> SubjectSessions { get; set; } 

    public  IReadOnlyList<SubjectSkillBM> SubjectSkills { get; set; }

    public  TopicBM Topic { get; set; }
}