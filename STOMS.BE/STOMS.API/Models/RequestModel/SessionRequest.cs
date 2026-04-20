
namespace STOMS.API.Models.RequestModel;

public class SessionFilterRequest
{
    public long? SessionId { get; set; }

    public long? RequestId { get; set; }

    public long? ProgramCoordinatorId { get; set; }

    public int? SessionNo { get; set; }

    // Hỗ trợ truyền nhiều status: số ("1","2") hoặc tên ("Pending","Approved")
    // Ví dụ: ?Statuses=1&Statuses=Approved&Statuses=Cancelled
    public List<string>? Statuses { get; set; }

    public long? SubjectSessionId { get; set; }

    public long? EventSessionId { get; set; }

    public string? Location { get; set; }

    public bool? IsOnline { get; set; }

    public long? BorrowingId { get; set; }

    public long? ReservationId { get; set; }

    // Filter theo team (thay thế /by-team/{teamId})
    public long? TeamId { get; set; }

    // Filter theo member (thay thế /by-request-and-member)
    public long? MemberId { get; set; }

    // true: chỉ lấy session đã có contract của member trong token
    // false: chỉ lấy session chưa có contract của member trong token
    public bool? HasContract { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
public class SessionCreateRequest
{
    public long RequestId { get; set; }

    public int SessionNo { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public string? Notes { get; set; }

    public string Status { get; set; }

    public long? SubjectSessionId { get; set; }

    public long? EventSessionId { get; set; }

    public int TeachersRequired { get; set; }

    public int TasRequired { get; set; }

    public string? Location { get; set; }

    public bool? IsOnline { get; set; }

    public long? BorrowingId { get; set; }

    public long? ReservationId { get; set; }

}

public class SessionUpdateRequest
{
    public int SessionNo { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public string? Notes { get; set; }

    public string Status { get; set; }

    public long? SubjectSessionId { get; set; }

    public long? EventSessionId { get; set; }

    public int TeachersRequired { get; set; }

    public int TasRequired { get; set; }

    public string? Location { get; set; }

    public bool? IsOnline { get; set; }

    public long? BorrowingId { get; set; }

    public long? ReservationId { get; set; }

}

public class CancelSessionsRequest
{
    public List<long> SessionIds { get; set; } = new();
}