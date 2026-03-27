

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

    // Detail: các contribution/expense gắn với transaction này (TransactionId).
    public IReadOnlyList<TransactionContributionItemResponse>? Contributions { get; set; }

    public IReadOnlyList<TransactionExpenseItemResponse>? Expenses { get; set; }
}

public class TransactionContributionItemResponse
{
    public long ContributionId { get; set; }
    public long MemberId { get; set; }
    public string? FullName { get; set; }
    public decimal? Amount { get; set; }
    public string? Description { get; set; }
    public string? PaymentImg { get; set; }
    public DateTime? CreatedAt { get; set; }
}

public class TransactionExpenseItemResponse
{
    public long ExpenseId { get; set; }
    public long? TaskReportId { get; set; }
    public TransactionExpenseTaskReportItemResponse? TaskReport { get; set; }
    public string? PaymentImg { get; set; }
    public long? ApprovedByMemberId { get; set; }
    public string? ApprovedByMemberFullName { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? CreatedAt { get; set; }
}

public class TransactionExpenseTaskReportItemResponse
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