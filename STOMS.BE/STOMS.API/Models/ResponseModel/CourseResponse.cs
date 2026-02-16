
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class CourseResponse
{
    public long CourseId { get; set; }

    public string CourseCode { get; set; }

    public string CourseName { get; set; }

    public string Status { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public  IReadOnlyList<CourseSubjectResponse> CourseSubjects { get; set; }
    public IReadOnlyList<RequestResponse> Requests { get; set; }
}