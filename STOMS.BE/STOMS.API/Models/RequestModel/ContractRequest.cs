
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

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
public class ContractCreateRequest
{
    [Required(ErrorMessage = "CreatedByMemberId là bắt buộc")]
    [Range(1, long.MaxValue, ErrorMessage = "CreatedByMemberId phải > 0")]
    public long CreatedByMemberId { get; set; }

    [Required(ErrorMessage = "SessionId là bắt buộc")]
    [Range(1, long.MaxValue, ErrorMessage = "SessionId phải > 0")]
    public long SessionId { get; set; }

    [Required(ErrorMessage = "Amount là bắt buộc")]
    [Range(0, double.MaxValue, ErrorMessage = "Amount phải ≥ 0")]
    public double Amount { get; set; }

    [Required(ErrorMessage = "ContractCode là bắt buộc")]
    [StringLength(255, ErrorMessage = "ContractCode tối đa 255 ký tự")]
    public string ContractCode { get; set; }
}
public class ContractInfoUpdateRequest
{
    [Required(ErrorMessage = "Amount là bắt buộc")]
    [Range(0, double.MaxValue, ErrorMessage = "Amount phải ≥ 0")]
    public double Amount { get; set; }

    [Required(ErrorMessage = "ContractCode là bắt buộc")]
    [StringLength(255, ErrorMessage = "ContractCode tối đa 255 ký tự")]
    public string ContractCode { get; set; }
}