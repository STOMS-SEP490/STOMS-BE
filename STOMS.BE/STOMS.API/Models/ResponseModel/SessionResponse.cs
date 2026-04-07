

namespace STOMS.API.Models.ResponseModel;

public class SessionResponse
{
    public long SessionId { get; set; }

    public long RequestId { get; set; }

    public int SessionNo { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public string Notes { get; set; }

    public string Status { get; set; }

    public long? SubjectSessionId { get; set; }

    public long? EventSessionId { get; set; }

    public int? TeachersRequired { get; set; }

    public int? TasRequired { get; set; }

    public string Location { get; set; }

    public bool? IsOnline { get; set; }

    public long? BorrowingId { get; set; }

    public long? ReservationId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public IReadOnlyList<AssignmentResponse> Assignments { get; set; }

    public IReadOnlyList<AttendanceResponse> Attendances { get; set; }

    public IReadOnlyList<ContractResponse> Contracts { get; set; } 

    public IReadOnlyList<TaskReportResponse> TaskReports { get; set; } 

    public IReadOnlyList<TeamSessionResponse> TeamSessions { get; set; }
    public EventSessionLiteResponse EventSession { get; set; }
    public IReadOnlyList<EventSessionSkillResponse> EventSessionSkill { get; set; }
    public SubjectSessionLiteResponse SubjectSession { get; set; }
    public RequestScheduleItem Request { get; set; }
    public IReadOnlyList<SubjectSkillResponse> SubjectSkill { get; set; }

}

public class SubjectSessionLiteResponse
{
    public long SubjectSessionId { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    public long? SubjectId { get; set; }

    public TimeSpan? Duration { get; set; }

    public int? SessionNo { get; set; }

    // chỉ lấy topic
    public string TopicName { get; set; }
}

public class EventSessionLiteResponse
{
    public long EventSessionId { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    public long? EventId { get; set; }

    public TimeSpan? Duration { get; set; }

    public int? SessionNo { get; set; }

    //  chỉ lấy danh sách topic name
    public IReadOnlyList<EventSessionTopicLiteResponse> Topics { get; set; }
}
public class EventSessionTopicLiteResponse
{
    public long TopicId { get; set; }

    public string TopicName { get; set; }

    public bool IsActive { get; set; }
}