
namespace STOMS.Service.BussinessModel;

public class CourseBM
{
    public long CourseId { get; set; }

    public string CourseCode { get; set; }

    public string CourseName { get; set; }

    public string Description { get; set; }

    public bool? IsActive { get; set; }

    public TimeSpan Duration { get; set; }

    public int NumberOfSubject { get; set; }

    public int NumberOfSession { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public IReadOnlyList<CourseSubjectBM> CourseSubjects { get; set; }

    public IReadOnlyList<RequestBM> Requests { get; set; }
}