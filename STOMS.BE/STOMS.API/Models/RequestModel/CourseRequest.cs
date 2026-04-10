
namespace STOMS.API.Models.RequestModel;

public class CourseFilterRequest
{
    public long? CourseId { get; set; }

    public string? CourseCode { get; set; }

    public string? CourseName { get; set; }

    public bool? IsActive { get; set; }

    public DateTime? UpdatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}


public class CourseSubjectItemRequest
{
    public long SubjectId { get; set; }
}

public class CourseCreateRequest
{
    public string? CourseCode { get; set; }

    public string? CourseName { get; set; }

    public string? Description { get; set; }

    /// <summary>Không bắt buộc. BE sẽ mặc định tạo IsActive = true.</summary>
    //public bool? IsActive { get; set; }

    /// <summary>Tuỳ chọn. Có thể null hoặc rỗng — không bắt buộc khi tạo course.</summary>
    public List<CourseSubjectItemRequest>? CourseSubjects { get; set; }
}

public class CourseUpdateRequest
{
    public string? CourseCode { get; set; }
    public string? CourseName { get; set; }
    public string? Description { get; set; }
}