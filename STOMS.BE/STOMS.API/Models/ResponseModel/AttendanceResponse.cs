namespace STOMS.API.Models.ResponseModel;

public class AttendanceResponse
{
    public long AttendanceId { get; set; }

    public long MemberId { get; set; }

    public long SessionId { get; set; }

    public DateTime? CheckinAt { get; set; }

    public DateTime? CheckoutAt { get; set; }

    public string Imgcheckin { get; set; }

    public string Imgcheckout { get; set; }

    public long? AttendanceByMemberId { get; set; }

    public string Note { get; set; }

    public AttendanceMemberBasicResponse Member { get; set; }

    public AttendanceSessionResponse Session { get; set; }
}

public class AttendanceMemberBasicResponse
{
    public long MemberId { get; set; }

    public string FullName { get; set; }

    public string AvatarUrl { get; set; }

    public string Phone { get; set; }

    public string Address { get; set; }

    public string Email { get; set; }
}

public class AttendanceSessionResponse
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
}

public class AttendanceCheckInBatchResponse
{
    public List<AttendanceResponse> CheckedIn { get; set; } = new();

    /// <summary>MemberId đã được điểm danh vào rồi nên bỏ qua.</summary>
    public List<long> SkippedMemberIds { get; set; } = new();
}

public class AttendanceCheckOutBatchResponse
{
    public List<AttendanceResponse> CheckedOut { get; set; } = new();

    /// <summary>MemberId chưa check-in nên không thể check-out.</summary>
    public List<long> NotCheckedInMemberIds { get; set; } = new();

    /// <summary>Message mô tả: "Các member sau chưa check-in nên không thể check-out: 1, 2, 3".</summary>
    public string Message { get; set; } = "";
}