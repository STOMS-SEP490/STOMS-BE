

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class CourseSubjectResponse
{
    public long CourseId { get; set; }

    public long SubjectId { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  CourseResponse Course { get; set; }

    public  SubjectResponse Subject { get; set; }
}