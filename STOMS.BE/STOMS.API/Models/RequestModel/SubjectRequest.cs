
namespace STOMS.API.Models.RequestModel;

public class SubjectFilterRequest
{
    public long? SubjectId { get; set; }

    public string? SubjectCode { get; set; }

    public string? SubjectName { get; set; }

    public string? Status { get; set; }

    public string? Description { get; set; }

    public long? TopicId { get; set; }

    public int? NumberOfSession { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class SubjectCreateRequest
{

    public string SubjectCode { get; set; }

    public string SubjectName { get; set; }

    public string Status { get; set; }

    public string Description { get; set; }

    public long? TopicId { get; set; }

    public int NumberOfSession { get; set; }

}

public class SubjectUpdateRequest
{

    public string Status { get; set; }

    public string Description { get; set; }

}