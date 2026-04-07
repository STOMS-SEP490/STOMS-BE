namespace STOMS.Service.BussinessModel;

public class ExpenseBM
{
    public long ExpenseId { get; set; }

    public long? TaskReportId { get; set; }

    public long? TransactionId { get; set; }

    public decimal? Amount { get; set; }

    public string Description { get; set; }

    public string PaymentImg { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public string RejectReason { get; set; }

    public short Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? StartAt { get; set; }   // từ ngày lọc
    public DateTime? EndAt { get; set; }     // đến ngày

    public MemberBM ApprovedByMember { get; set; }

    public TaskReportBM TaskReport { get; set; }

    public TransactionBM Transaction { get; set; }
}
