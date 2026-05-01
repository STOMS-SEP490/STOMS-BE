
namespace STOMS.API.Models.RequestModel;

public class RequestFilterRequest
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

    /// <summary>
    /// Lọc request có ít nhất một session với status trong danh sách. Query: hỗ trợ số (1,2) hoặc tên enum (Pending, Approved).
    /// </summary>
    public List<string>? SessionStatuses { get; set; }

    /// <summary>
    /// Lọc request có ít nhất một session có assignment với status trong danh sách.
    /// Hỗ trợ số (1–4) hoặc tên enum: Pending, Approved, Rejected, Cancelled.
    /// </summary>
    public List<string>? AssignmentStatuses { get; set; }

    /// <summary>
    /// Lọc request theo loại yêu cầu. Hỗ trợ số: 1 (Subject), 2 (Course), 3 (Event).
    /// </summary>
    public List<int>? RequestTypes { get; set; }

    /// <summary>
    /// Nếu true: chỉ lấy các request mà tồn tại ít nhất 1 session
    /// mà memberId lấy từ token chưa tạo TaskReport cho session đó.
    /// </summary>
    public bool? IsMissingTaskReportForSessionsByMember { get; set; }

    public bool? IsAssignmentApprovalNeeded { get; set; }

    /// <summary>
    /// Nếu true: chỉ lấy các request có assignment cần phân công nhân sự (do người gọi phân công:
    /// AssignedByMemberId = memberId trong token; Pending + chưa gán StaffMemberId, hoặc Rejected).
    /// </summary>
    public bool? IsNeedingStaffAssignment { get; set; }

    public long? TeamId { get; set; }

    public bool? IsCourseOrSubjectRequest { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateOnly? StartAt { get; set; }   // từ ngày lọc theo request startAt
    public DateOnly? EndAt { get; set; }     // đến ngày

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

/// <summary>
/// Session item when creating a Request. FE sends StartAt/EndAt (calculated on FE).
/// </summary>
/// <summary>
/// Attachment item khi tạo Request - người tạo có thể thêm hoặc không.
/// </summary>
public class RequestAttachmentCreateItem
{
    public string FileName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    /// <summary>Nếu null, dùng ProgramCoordinatorId (người tạo).</summary>
    public long? UploadedByMemberId { get; set; }
}

public class RequestSessionCreateItem
{
    public int SessionNo { get; set; }

    /// <summary>Bắt buộc khi tạo/cập nhật request; null hoặc bỏ trường sẽ bị từ chối ở service.</summary>
    public DateTime? StartAt { get; set; }

    /// <summary>Bắt buộc khi tạo/cập nhật request; null hoặc bỏ trường sẽ bị từ chối ở service.</summary>
    public DateTime? EndAt { get; set; }

    public string? Notes { get; set; }

    public long? SubjectSessionId { get; set; }

    public long? EventSessionId { get; set; }

    public int TeachersRequired { get; set; }

    public int TasRequired { get; set; }

    public string? Location { get; set; }

    public bool? IsOnline { get; set; }
}

public class RequestCreateRequest
{
    public long? SubjectId { get; set; }

    public long? CourseId { get; set; }

    public long? EventId { get; set; }

    public DateOnly? StartDate { get; set; }

    public bool IsContinuous { get; set; }

    public string? RequestName { get; set; }

    public string? CustomerName { get; set; }

    public string? Note { get; set; }

    /// <summary>
    /// Sessions do FE gửi lên (Event: user chọn tự do; Subject: FE tính EndAt = StartAt + Duration).
    /// Bắt buộc có ít nhất 1 phiên.
    /// </summary>
    public List<RequestSessionCreateItem>? Sessions { get; set; }
}



/// <summary>
/// Cấu trúc giống RequestCreateRequest. Update validate và thay thế toàn bộ Sessions.
/// Đính kèm không cập nhật qua API này; dùng endpoint attachments theo requestId.
/// </summary>
public class RequestUpdateRequest
{
    public long? SubjectId { get; set; }

    public long? CourseId { get; set; }

    public long? EventId { get; set; }

    public DateOnly StartDate { get; set; }

    public bool IsContinuous { get; set; }

    public string RequestName { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string? Note { get; set; }

    public List<RequestSessionCreateItem> Sessions { get; set; } = new();
}

public class RequestCancelRequest
{
    public string? Reason { get; set; }
}

//public class RequestApproveRequest
//{
//    public long? ApprovedByMemberId { get; set; }
//}

public class RequestRejectRequest
{
    /// <summary>
    /// Lý do từ chối yêu cầu.
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Member thực hiện từ chối (lưu vào ApprovedByMemberId – ai duyệt/từ chối).
    /// </summary>
    //public long? ApprovedByMemberId { get; set; }
}

public class RequestApproveRequest
{
    /// <summary>
    /// Nếu false: trả về cảnh báo về khả năng đáp ứng nhân viên.
    /// Nếu true: phê duyệt ngay lập tức.
    /// </summary>
    public bool IsConfirmed { get; set; }
}