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

    public bool? IsMissingTaskReportForSessionsByMember { get; set; }

    /// <summary>
    /// Nếu true: chỉ lấy các request mà tồn tại ít nhất 1 session có assignment
    /// đang Pending (status = 1) và StaffMemberId != null. (Cần duyệt phân công)
    /// </summary>
    public bool? IsAssignmentApprovalNeeded { get; set; }

    /// <summary>
    /// MemberId lấy từ token (dùng cho điều kiện IsMissingTaskReportForSessionsByMember).
    /// </summary>
    public long? MissingTaskReportMemberId { get; set; }

    public long? TeamId { get; set; }

    public bool? IsCourseOrSubjectRequest { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateOnly? StartAt { get; set; }   // từ ngày lọc theo request startAt
    public DateOnly? EndAt { get; set; }     // đến ngày
}

