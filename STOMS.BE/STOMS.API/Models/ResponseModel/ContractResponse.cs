
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class ContractResponse
{
    public long ContractId { get; set; }

    public long CreatedByUserId { get; set; }

    public long SessionId { get; set; }

    public double? Amount { get; set; }

    public string ContractCode { get; set; }

    public bool? IsPaid { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public UserResponse CreatedByUser { get; set; }

    public SessionResponse Session { get; set; }
}