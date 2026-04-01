namespace STOMS.API.Models.ResponseModel;

/// <summary>
/// Các trường tương ứng bảng Course (không kèm quan hệ con).
/// </summary>
public class RequestCourseInfoResponse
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
}

/// <summary>
/// Các trường tương ứng bảng Subject (không kèm quan hệ con).
/// </summary>
public class RequestSubjectInfoResponse
{
    public long SubjectId { get; set; }

    public string SubjectCode { get; set; }

    public string SubjectName { get; set; }

    public bool IsActive { get; set; }

    public string Description { get; set; }

    public long? TopicId { get; set; }

    public TimeSpan Duration { get; set; }

    public int NumberOfSession { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Các trường tương ứng bảng Event (không kèm quan hệ con).
/// </summary>
public class RequestEventInfoResponse
{
    public long EventId { get; set; }

    public string EventCode { get; set; }

    public string EventName { get; set; }

    public bool IsActive { get; set; }

    public string Description { get; set; }

    public TimeSpan Duration { get; set; }

    public int NumberOfSession { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Program Coordinator (Member): chỉ các trường hiển thị cơ bản.
/// </summary>
public class RequestProgramCoordinatorResponse
{
    public long MemberId { get; set; }

    public long UserId { get; set; }

    public string FullName { get; set; }

    public string AvatarUrl { get; set; }

    public string Phone { get; set; }

    public string Email { get; set; }
}
