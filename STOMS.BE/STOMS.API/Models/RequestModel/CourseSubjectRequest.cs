

namespace STOMS.API.Models.RequestModel;

public class CourseSubjectFilterRequest
{
    public long? CourseId { get; set; }

    public long? SubjectId { get; set; }

    public DateTime? CreatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class CourseSubjectCreateRequest
{
    public long CourseId { get; set; }

    public long SubjectId { get; set; }

}