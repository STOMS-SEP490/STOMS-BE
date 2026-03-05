

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class AttendanceResponse
{
    public long AttendanceId { get; set; }

    public long MemberId { get; set; }

    public long SessionId { get; set; }

    public DateTime? CheckinAt { get; set; }

    public DateTime? CheckoutAt { get; set; }

    public long? AttendanceByMemberId { get; set; }

    public string Note { get; set; }


    public  SessionResponse Session { get; set; }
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