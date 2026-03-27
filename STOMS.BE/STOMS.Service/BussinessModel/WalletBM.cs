using STOMS.Service.BussinessModel;

namespace STOMS.Service.BussinessModel;

public class WalletBM
{
    public long WalletId { get; set; }

    public long MemberId { get; set; }

    public string WalletName { get; set; }

    public decimal Balance { get; set; }

    public string Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public MemberBM Member { get; set; }

    // Danh sách transaction thuộc ví.
    public IReadOnlyList<TransactionBM>? Transactions { get; set; }
}
