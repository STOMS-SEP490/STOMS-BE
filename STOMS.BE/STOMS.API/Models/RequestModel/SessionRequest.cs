
namespace STOMS.API.Models.RequestModel;

public class SessionFilterRequest
{
    public long? SessionId { get; set; }

    public long? RequestId { get; set; }

    public int? SessionNo { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public string? Notes { get; set; }

    public string? Status { get; set; }

    public long? SubjectSessionId { get; set; }

    public long? EventSessionId { get; set; }

    public int? TeachersRequired { get; set; }

    public int? TasRequired { get; set; }

    public string? Location { get; set; }

    public bool? IsOnline { get; set; }

    public long? BorrowingId { get; set; }

    public long? ReservationId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
    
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