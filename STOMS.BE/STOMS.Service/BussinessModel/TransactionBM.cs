

using STOMS.Service.Common;

namespace STOMS.Service.BussinessModel;

public class TransactionBM
{
    public long TransactionId { get; set; }

    public decimal? Amount { get; set; }

    public string PaymentImg { get; set; }

    public long? MemberId { get; set; }

    public decimal? FundTotal { get; set; }

    public TransactionType Type { get; set; }

    public long? TaskReportId { get; set; }

    public string Description { get; set; }

    public TransactionApprovalStatus ApprovalStatus { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public string RejectedReason { get; set; }

    public MemberBM ApprovedByMember { get; set; }

    public TaskReportBM TaskReport { get; set; }

    public MemberBM Member { get; set; }
}