
namespace STOMS.API.Models.RequestModel;

public class CourseFilterRequest
{
    public long? CourseId { get; set; }

    public string? CourseCode { get; set; }

    public string? CourseName { get; set; }

    public string? Status { get; set; }

    public DateTime? UpdatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}


public class CourseCreateRequest
{

    public string CourseCode { get; set; }

    public string CourseName { get; set; }

    public string Status { get; set; }
}

public class CourseUpdateRequest
{
    public string Status { get; set; }
}