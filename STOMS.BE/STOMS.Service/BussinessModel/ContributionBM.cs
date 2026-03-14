namespace STOMS.Service.BussinessModel;

public class ContributionBM
{
    public long ContributionId { get; set; }

    public long MemberId { get; set; }

    public long TransactionId { get; set; }

    public decimal? Amount { get; set; }

    public string Description { get; set; }

    public string PaymentImg { get; set; }

    public DateTime? CreatedAt { get; set; }

    public MemberBM Member { get; set; }

    public TransactionBM Transaction { get; set; }
}
