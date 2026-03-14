

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class TransactionResponse
{
    public long TransactionId { get; set; }

    public long WalletId { get; set; }

    public decimal Amount { get; set; }

    public short TransactionType { get; set; }

    public string Description { get; set; }

    public DateTime? TransactionDate { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public WalletResponse Wallet { get; set; }

    public MemberResponse CreatedByMember { get; set; }
}