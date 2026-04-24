namespace STOMS.Service.BussinessModel;

/// <summary>
/// Business model dùng riêng cho filter Request (không dùng chung với RequestBM domain).
/// </summary>
public class RequestFilterBM
{
    public long? RequestId { get; set; }

    public long? ProgramCoordinatorId { get; set; }

    public long? SubjectId { get; set; }

    public long? CourseId { get; set; }

    public long? EventId { get; set; }

    public string? RequestCode { get; set; }

    public string? RequestName { get; set; }

    public string? CustomerName { get; set; }

    public string? Reason { get; set; }

    public List<string>? Statuses { get; set; }

    public List<string>? SessionStatuses { get; set; }

    public List<string>? AssignmentStatuses { get; set; }

    /// <summary>
    /// Lọc theo loại request: 1 = Subject, 2 = Course, 3 = Event.
    /// </summary>
    public List<int>? RequestTypes { get; set; }

    public bool? IsMissingTaskReportForSessionsByMember { get; set; }
    
    public bool? IsAssignmentApprovalNeeded { get; set; }

    /// <summary>
    /// Kết hợp với <see cref="AssignedByMemberIdForFilter"/>: lọc assignment cần phân công nhân sự do member đó tạo (Pending chưa gán nhân sự hoặc Rejected).
    /// </summary>
    public bool? IsNeedingStaffAssignment { get; set; }

    /// <summary>MemberId người phân công (từ token khi IsNeedingStaffAssignment = true).</summary>
    public long? AssignedByMemberIdForFilter { get; set; }

    public long? MissingTaskReportMemberId { get; set; }

    public long? TeamId { get; set; }

    /// <summary>
    /// Chỉ lấy các request có ít nhất 1 session mà member này tham gia (dựa trên Assignments.StaffMemberId).
    /// Dùng nội bộ (set từ token) cho role Teacher/TA.
    /// </summary>
    public long? ParticipatingMemberId { get; set; }

    public bool? IsCourseOrSubjectRequest { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateOnly? StartAt { get; set; }   // từ ngày lọc theo request startAt
    public DateOnly? EndAt { get; set; }     // đến ngày
}

