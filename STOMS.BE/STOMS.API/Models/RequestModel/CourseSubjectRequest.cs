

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

/// <summary>Gán nhiều môn (subject) cho một khóa học (course).</summary>
public class CourseSubjectBulkCreateRequest
{
    public long CourseId { get; set; }

    public List<long> SubjectIds { get; set; } = new();
}

/// <summary>Gỡ một hoặc nhiều môn khỏi khóa (courseId lấy từ route).</summary>
public class CourseSubjectBulkRemoveRequest
{
    public List<long> SubjectIds { get; set; } = new();
}