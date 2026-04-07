namespace STOMS.Service.BussinessModel;

public class TransactionDetailBM : TransactionBM
{
    public IReadOnlyList<TransactionContributionItemBM>? ContributionItems { get; set; }
    public IReadOnlyList<TransactionExpenseItemBM>? ExpenseItems { get; set; }
}

public class TransactionContributionItemBM
{
    public long ContributionId { get; set; }
    public long MemberId { get; set; }
    public string? FullName { get; set; }
    public decimal? Amount { get; set; }
    public string? Description { get; set; }
    public string? PaymentImg { get; set; }
    public DateTime? CreatedAt { get; set; }
}

public class TransactionExpenseItemBM
{
    public long ExpenseId { get; set; }
    public long? TaskReportId { get; set; }
    public TransactionExpenseTaskReportItemBM? TaskReport { get; set; }
    public string? PaymentImg { get; set; }
    public long? ApprovedByMemberId { get; set; }
    public string? ApprovedByMemberFullName { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? CreatedAt { get; set; }
}

public class TransactionExpenseTaskReportItemBM
{
    public long TaskReportId { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public DateTime? StartAt { get; set; }
    public DateTime? EndAt { get; set; }
    public long? SessionId { get; set; }
    public int? SessionNo { get; set; }
    public string? RequestCode { get; set; }
}

