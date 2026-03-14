namespace STOMS.API.Models.ResponseModel;

public class ContributionResponse
{
    public long ContributionId { get; set; }

    public long MemberId { get; set; }

    public long TransactionId { get; set; }

    public decimal? Amount { get; set; }

    public string Description { get; set; }

    public string PaymentImg { get; set; }

    public DateTime? CreatedAt { get; set; }

    public MemberResponse Member { get; set; }

    public TransactionResponse Transaction { get; set; }
}

