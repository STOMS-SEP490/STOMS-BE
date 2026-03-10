
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class ContractResponse
{
    public long ContractId { get; set; }

    public long CreatedByMemberId { get; set; }

    public long SessionId { get; set; }

    public double? Amount { get; set; }

    public string ContractCode { get; set; }

    public bool? IsPaid { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public UserContractItemResponse CreatedByUser { get; set; }

    public SessionContractItemResponse Session { get; set; }

    public RequestContractItemResponse Request { get; set; }

}

public class UserContractItemResponse
{
    public string Email { get; set; }
    public long RoleId { get; set; }
    public MemberContractItemResponse Member { get; set; }
}

public class MemberContractItemResponse
{
    public long MemberId { get; set; }
    public string AvatarUrl { get; set; }

    public string FullName { get; set; }

    public string Phone { get; set; }

    public string Address { get; set; }

    public string Cin { get; set; }

    public string BankCode { get; set; }

    public string BankName { get; set; }

    public string TaxNumber { get; set; }

}

public class SessionContractItemResponse
{
    public int SessionNo { get; set; }

    public DateTime StartAt { get; set; }
    public string SessionTitle { get; set; }

    public DateTime EndAt { get; set; }
    public string Status { get; set; }

    public string Location { get; set; }

    public bool? IsOnline { get; set; }

}
public class RequestContractItemResponse
{
    public long RequestId { get; set; }

    public string RequestCode { get; set; }

    public string RequestName { get; set; }


}