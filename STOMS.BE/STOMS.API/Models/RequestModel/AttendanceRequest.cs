

namespace STOMS.API.Models.RequestModel;

public class AttendanceFilterRequest
{
    public long? AttendanceId { get; set; }

    public long? MemberId { get; set; }

    public long? SessionId { get; set; }

    public DateTime? CheckinAt { get; set; }

    public DateTime? CheckoutAt { get; set; }

    public long? AttendanceByMemberId { get; set; }

    public string? Note { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class AttendanceCreateRequest
{

    public long MemberId { get; set; }

    public long SessionId { get; set; }

    public DateTime? CheckinAt { get; set; }

    public long? AttendanceByMemberId { get; set; }

    public string Note { get; set; }
}

public class AttendanceUpdateRequest
{

    public DateTime? CheckoutAt { get; set; }

    public long? AttendanceByMemberId { get; set; }

    public string Note { get; set; }
}