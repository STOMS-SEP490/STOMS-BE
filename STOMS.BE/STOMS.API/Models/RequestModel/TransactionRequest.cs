

namespace STOMS.API.Models.RequestModel;

public class TransactionFilterRequest
{
    public long? TransactionId { get; set; }

    public long? WalletId { get; set; }

    public decimal? Amount { get; set; }

    public short? TransactionType { get; set; }

    public string? Description { get; set; }

    public long? CreatedBy { get; set; }

    // Lọc theo transaction_date của transaction
    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }


    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class TransactionCreateRequest
{

    public long WalletId { get; set; }

    public decimal Amount { get; set; }

    public short TransactionType { get; set; }

    public string Description { get; set; }

    public DateTime? TransactionDate { get; set; }


}
public class TransactionUpdateRequest
{
    public string Description { get; set; }

    public DateTime? TransactionDate { get; set; }

}