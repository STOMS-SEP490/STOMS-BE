

namespace STOMS.Service.BussinessModel;

public  class TransactionBM
{
    public long TransactionId { get; set; }

    public decimal? Amount { get; set; }

    public string PaymentImg { get; set; }

    public long? UserId { get; set; }

    public decimal? FundTotal { get; set; }

    public string Type { get; set; }

    public long? TaskReportId { get; set; }

    public string Description { get; set; }

    public string ApprovalStatus { get; set; }

    public long? ApprovedByUserId { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public string RejectedReason { get; set; }

    public  UserBM ApprovedByUser { get; set; }

    public  TaskReportBM TaskReport { get; set; }

    public  UserBM User { get; set; }
}