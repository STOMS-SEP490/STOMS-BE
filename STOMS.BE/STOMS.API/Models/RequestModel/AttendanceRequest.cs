using Microsoft.AspNetCore.Http;

namespace STOMS.API.Models.RequestModel;

public class AttendanceFilterRequest
{
    public long? AttendanceId { get; set; }

    public long? MemberId { get; set; }

    public long? SessionId { get; set; }

    public DateTime? CheckinAt { get; set; }

    public DateTime? CheckoutAt { get; set; }

    public long? AttendanceByMemberId { get; set; }

    /// <summary>
    /// Nếu có: chỉ lấy attendance mà tồn tại assignment trong cùng session với
    /// StaffMemberId = MemberId của attendance và member đó có TeamId khớp.
    /// </summary>
    public long? TeamId { get; set; }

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

public class AttendanceDelegateRequest
{
    public long SessionId { get; set; }

    /// <summary>Member được uỷ quyền điểm danh cho session.</summary>
    public long DelegateToMemberId { get; set; }
}

public class AttendanceCheckRequest
{
    public long SessionId { get; set; }

    public long MemberId { get; set; }

    public string? Note { get; set; }
}

/// <summary>Một phần tử trong danh sách điểm danh hàng loạt.</summary>
public class AttendanceCheckItemRequest
{
    public long MemberId { get; set; }

    public string? Note { get; set; }
}

/// <summary>Check-in hàng loạt: SessionId + danh sách MemberId (và Note từng người) + ảnh chụp. Member đã check-in rồi thì bỏ qua.</summary>
public class AttendanceCheckInBatchRequest
{
    public long SessionId { get; set; }

    public List<AttendanceCheckItemRequest> Items { get; set; } = new();

    /// <summary>Ảnh chụp lúc check-in (bắt buộc). Upload qua multipart/form-data.</summary>
    public IFormFile? Image { get; set; }
}

/// <summary>Check-out hàng loạt. Member chưa check-in thì không check-out, trả về trong NotCheckedInMemberIds.</summary>
public class AttendanceCheckOutBatchRequest
{
    public long SessionId { get; set; }

    public List<AttendanceCheckItemRequest> Items { get; set; } = new();

    /// <summary>Ảnh chụp lúc check-out (bắt buộc). Upload qua multipart/form-data.</summary>
    public IFormFile? Image { get; set; }
}