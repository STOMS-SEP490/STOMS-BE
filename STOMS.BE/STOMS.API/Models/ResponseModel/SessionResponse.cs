
using STOMS.Repository.Models;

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

    public IReadOnlyList<EventSessionSkillResponse> EventSessionSkill { get; set; }
    public IReadOnlyList<SubjectSkillResponse> SubjectSkill { get; set; }

}