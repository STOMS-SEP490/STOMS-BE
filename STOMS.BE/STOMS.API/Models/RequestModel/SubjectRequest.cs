using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace STOMS.API.Models.RequestModel;

public class SubjectSessionItemRequest
{
    public string Title { get; set; }

    public string Description { get; set; }

    public int? SessionNo { get; set; }

    [Required(ErrorMessage = "Duration là bắt buộc")]
    public TimeSpan? Duration { get; set; }
}

public class SubjectFilterRequest
{
    public long? SubjectId { get; set; }

    public string? SubjectCode { get; set; }

    public string? SubjectName { get; set; }

    public bool? IsActive { get; set; }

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

    /// <summary>Không bắt buộc. BE sẽ mặc định tạo IsActive = true.</summary>
    //public bool? IsActive { get; set; }

    public string Description { get; set; }

    public long? TopicId { get; set; }

    //public int NumberOfSession { get; set; }

    public List<SubjectSessionItemRequest> SubjectSessions { get; set; }
}

public class SubjectUpdateRequest
{
    public string SubjectCode { get; set; }
    public string SubjectName { get; set; }
    public string Description { get; set; }
    public long? TopicId { get; set; }
}

public class SubjectAssignTopicRequest
{
    public long? TopicId { get; set; }
}