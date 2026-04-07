

namespace STOMS.Service.BussinessModel;

public class TransactionBM
{
    public long TransactionId { get; set; }

    public long WalletId { get; set; }

    public decimal Amount { get; set; }

    public short TransactionType { get; set; }

    public string Description { get; set; }

    public DateTime? TransactionDate { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public WalletBM Wallet { get; set; }

    public MemberBM CreatedByMember { get; set; }

    public IReadOnlyList<ContributionBM> Contributions { get; set; }

    public IReadOnlyList<ExpenseBM> Expenses { get; set; }
}