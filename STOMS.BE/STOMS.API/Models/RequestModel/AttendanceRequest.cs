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

    /// <summary>
    /// Member đang giữ quyền điểm danh trước đó (AttendanceByMemberId hiện tại).
    /// Team Leader sẽ chuyển toàn bộ Attendance trong session mà member này đang phụ trách sang DelegateToMemberId.
    /// </summary>
    public long PreviousAttendanceByMemberId { get; set; }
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

/// <summary>
/// Check-in hàng loạt qua multipart/form-data.
/// Items và Images ghép với nhau theo index (Items[0] tương ứng Images[0]).
/// Các ảnh có cùng tên file sẽ chỉ upload Cloudinary 1 lần và dùng chung URL.
/// </summary>
public class AttendanceCheckInBatchRequest
{
    public long SessionId { get; set; }

    public List<AttendanceCheckItemRequest> Items { get; set; } = new();

    /// <summary>Danh sách ảnh tương ứng theo index với Items. Phải có đủ số lượng bằng Items.</summary>
    public List<IFormFile> Images { get; set; } = new();
}

/// <summary>
/// Check-out hàng loạt qua multipart/form-data.
/// Items và Images ghép với nhau theo index (Items[0] tương ứng Images[0]).
/// Các ảnh có cùng tên file sẽ chỉ upload Cloudinary 1 lần và dùng chung URL.
/// </summary>
public class AttendanceCheckOutBatchRequest
{
    public long SessionId { get; set; }

    public List<AttendanceCheckItemRequest> Items { get; set; } = new();

    /// <summary>Danh sách ảnh tương ứng theo index với Items. Phải có đủ số lượng bằng Items.</summary>
    public List<IFormFile> Images { get; set; } = new();
}

/// <summary>
/// Huỷ check-in hoặc check-out của một bản ghi điểm danh.
/// IsCheckIn = true → reset checkin (và cả checkout nếu đã có); false → reset checkout.
/// </summary>
public class AttendanceResetRequest
{
    /// <summary>true = huỷ check-in (reset cả checkout nếu đã có); false = huỷ check-out.</summary>
    public bool IsCheckIn { get; set; }

    /// <summary>Ghi chú lý do huỷ (tuỳ chọn).</summary>
    public string? Note { get; set; }
}