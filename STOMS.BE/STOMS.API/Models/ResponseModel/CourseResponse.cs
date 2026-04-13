
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class CourseResponse
{
    public long CourseId { get; set; }

    public string CourseCode { get; set; }

    public string CourseName { get; set; }
    public string Description { get; set; }

    public bool IsActive { get; set; }

    public TimeSpan Duration { get; set; }

    public int NumberOfSubject { get; set; }

    public int NumberOfSession { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public  IReadOnlyList<CourseSubjectResponse> CourseSubjects { get; set; }
    public IReadOnlyList<RequestScheduleItem> Requests { get; set; }
}