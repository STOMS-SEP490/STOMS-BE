namespace STOMS.API.Models.ResponseModel;

public class WalletResponse
{
    public long WalletId { get; set; }

    public long MemberId { get; set; }

    public string WalletName { get; set; }

    public decimal Balance { get; set; }

    public string Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public MemberResponse Member { get; set; }

    // Danh sách giao dịch thuộc ví này.
    // Lưu ý: trong controller sẽ set `tx.Wallet = null` để tránh vòng lặp JSON.
    public IReadOnlyList<TransactionResponse>? Transactions { get; set; }
}

