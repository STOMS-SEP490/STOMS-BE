
using STOMS.Repository.Models;
using System.ComponentModel.DataAnnotations;

namespace STOMS.API.Models.RequestModel;

public class ContractFilterRequest
{
    public long? CreatedByMemberId { get; set; }

    public long? SessionId { get; set; }

    public double? Amount { get; set; }

    public string? ContractCode { get; set; }

    public bool? IsPaid { get; set; }

    // Lọc theo created_at của contract
    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
public class ContractCreateRequest
{
    // Để controller/service tự validate và trả message tiếng Việt (tránh lỗi validation mặc định của ApiController)
    public long? SessionId { get; set; }

    public double? Amount { get; set; }

    public string? ContractCode { get; set; }
}
public class ContractInfoUpdateRequest
{
    // Để controller/service tự validate và trả message tiếng Việt (tránh lỗi validation mặc định của ApiController)
    public double? Amount { get; set; }

    public string? ContractCode { get; set; }
}