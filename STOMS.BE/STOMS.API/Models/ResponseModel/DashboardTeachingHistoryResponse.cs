namespace STOMS.API.Models.ResponseModel;

public class DashboardTeachingHistoryItemResponse
{
    public long SessionId { get; set; }
    public int SessionNo { get; set; }

    /// <summary>Displayed as "TÊN PHIÊN".</summary>
    public string SessionTitle { get; set; } = string.Empty;

    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }

    /// <summary>Displayed as "ĐỊA ĐIỂM" (e.g. "Online" or "Phòng A102").</summary>
    public string Location { get; set; } = string.Empty;

    public bool? IsOnline { get; set; }

    /// <summary>Displayed as "VAI TRÒ" (e.g. "Giáo viên", "Trợ giảng").</summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>Displayed as "TRẠNG THÁI" (e.g. "Hoàn thành").</summary>
    public string Status { get; set; } = string.Empty;
    public RequestContractItemResponse Request { get; set; }

    public ContractItemResponse Contract { get; set; }

}

public class ContractItemResponse
{
    public long ContractId { get; set; }

    public long CreatedByMemberId { get; set; }

    public long SessionId { get; set; }

    public double? Amount { get; set; }

    public string ContractCode { get; set; }

    public bool? IsPaid { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

}

