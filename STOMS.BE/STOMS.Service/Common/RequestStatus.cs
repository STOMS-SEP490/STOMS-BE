namespace STOMS.Service.Common;

/// <summary>
/// Trạng thái yêu cầu (Request).
/// Flow: PENDING → REJECTED | APPROVED → ASSIGNING → PUBLIC → COMPLETED
/// </summary>
public enum RequestStatus
{
    /// <summary>Chờ duyệt.</summary>
    PENDING,

    /// <summary>Đã từ chối.</summary>
    REJECTED,

    /// <summary>Đã duyệt.</summary>
    APPROVED,

    /// <summary>Đang phân bổ.</summary>
    ASSIGNING,

    /// <summary>Công khai.</summary>
    PUBLIC,

    /// <summary>Đã hoàn thành.</summary>
    COMPLETED,

    /// <summary>Đã hủy.</summary>
    CANCELLED
}
