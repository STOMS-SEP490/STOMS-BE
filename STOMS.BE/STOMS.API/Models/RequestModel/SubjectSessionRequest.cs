

namespace STOMS.API.Models.RequestModel;

public class SubjectSessionFilterRequest
{
    public long? SubjectSessionId { get; set; }

    public string? Title { get; set; }

    public string? Description { get; set; }

    public long? SubjectId { get; set; }

    public TimeSpan? Duration { get; set; }

    public int? SessionNo { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class SubjectSessionCreateRequest
{
    public string Title { get; set; }

    public string Description { get; set; }

    public long SubjectId { get; set; }

    public TimeSpan Duration { get; set; }

    public int SessionNo { get; set; }

    public DateTime UpdatedAt { get; set; }
}

public class SubjectSessionUpdateRequest
{
    public string Title { get; set; }

    public string Description { get; set; }

    public TimeSpan? Duration { get; set; }
}
