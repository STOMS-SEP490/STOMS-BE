
namespace STOMS.API.Models.RequestModel;

public class RequestFilterRequest
{
    public long? RequestId { get; set; }

    public long? SalesUserId { get; set; }

    public long? SubjectId { get; set; }

    public long? CourseId { get; set; }

    public long? EventId { get; set; }

    public DateOnly? StartDate { get; set; }

    public int? SessionsRequired { get; set; }

    public string? RequestCode { get; set; }

    public string? RequestName { get; set; }

    public string? CustomerName { get; set; }

    public string? Note { get; set; }

    public string? Reason { get; set; }

    /// <summary>Filter 1 status (giữ backward compatible).</summary>
    public string? Status { get; set; }

    /// <summary>Filter nhiều status - FE gửi ?Statuses=Pending&amp;Statuses=Approved. Ưu tiên hơn Status nếu có.</summary>
    public List<string>? Statuses { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByUserId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
    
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
    /// <summary>Nếu null, dùng SalesUserId (người tạo).</summary>
    public long? UploadedByUserId { get; set; }
}

public class RequestSessionCreateItem
{
    public int SessionNo { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public string? Notes { get; set; }

    public string Status { get; set; } = "Pending";

    public long? SubjectSessionId { get; set; }

    public long? EventSessionId { get; set; }

    public int TeachersRequired { get; set; }

    public int TasRequired { get; set; }

    public string? Location { get; set; }

    public bool? IsOnline { get; set; }

    public long? BorrowingId { get; set; }

    public long? ReservationId { get; set; }
}

public class RequestCreateRequest
{
    public long SalesUserId { get; set; }

    public long? SubjectId { get; set; }

    public long? CourseId { get; set; }

    public long? EventId { get; set; }

    public DateOnly StartDate { get; set; }

    public string RequestName { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string? Note { get; set; }

    public string Status { get; set; } = "Pending";

    /// <summary>
    /// Sessions do FE gửi lên (Event: user chọn tự do; Subject: FE tính EndAt = StartAt + Duration).
    /// Bắt buộc có ít nhất 1 phiên.
    /// </summary>
    public List<RequestSessionCreateItem> Sessions { get; set; } = new();

    /// <summary>
    /// Attachments tùy chọn - người tạo có thể thêm file đính kèm khi tạo request.
    /// </summary>
    public List<RequestAttachmentCreateItem>? Attachments { get; set; }
}



public class RequestUpdateRequest
{
    public long SalesUserId { get; set; }

    public long SubjectId { get; set; }

    public long CourseId { get; set; }

    public long EventId { get; set; }

    public DateOnly StartDate { get; set; }

    public int SessionsRequired { get; set; }

    public string RequestCode { get; set; }

    public string RequestName { get; set; }

    public string CustomerName { get; set; }

    public string? Note { get; set; }

    public string Reason { get; set; }
}

public class RequestCancelRequest
{
    public string? Reason { get; set; }
}

public class RequestApproveRequest
{
    public long? ApprovedByUserId { get; set; }
}

public class RequestRejectRequest
{
    /// <summary>
    /// Lý do từ chối yêu cầu.
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// User thực hiện từ chối (lưu vào ApprovedByUserId – ai duyệt/từ chối).
    /// </summary>
    public long? ApprovedByUserId { get; set; }
}