namespace STOMS.API.Models.ResponseModel;

public class DashboardTeachingHistoryItemResponse
{
    public long SessionId { get; set; }

    /// <summary>Displayed as "TÊN PHIÊN".</summary>
    public string SessionName { get; set; } = string.Empty;

    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }

    /// <summary>Displayed as "ĐỊA ĐIỂM" (e.g. "Online" or "Phòng A102").</summary>
    public string Location { get; set; } = string.Empty;

    public bool? IsOnline { get; set; }

    /// <summary>Displayed as "VAI TRÒ" (e.g. "Giáo viên", "Trợ giảng").</summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>Displayed as "TRẠNG THÁI" (e.g. "Hoàn thành").</summary>
    public string Status { get; set; } = string.Empty;
}

