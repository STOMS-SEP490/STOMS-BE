
namespace STOMS.API.Models.RequestModel;

public class ContractFilterRequest
{
    public long? ContractId { get; set; }

    public long? CreatedByUserId { get; set; }

    public long? SessionId { get; set; }

    public double? Amount { get; set; }

    public string? ContractCode { get; set; }

    public bool? IsPaid { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class ContractCreateRequest
{
    public long CreatedByUserId { get; set; }

    public long SessionId { get; set; }

    public double? Amount { get; set; }

    public string ContractCode { get; set; }

    public bool? IsPaid { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

public class ContractUpdateRequest
{
    public double? Amount { get; set; }

    public string ContractCode { get; set; }

    public bool? IsPaid { get; set; }

}