

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class TransactionResponse
{
    public long TransactionId { get; set; }

    public decimal? Amount { get; set; }

    public string PaymentImg { get; set; }

    public long? MemberId { get; set; }

    public decimal? FundTotal { get; set; }

    public string Type { get; set; }

    public long? TaskReportId { get; set; }

    public string Description { get; set; }

    public string ApprovalStatus { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public string RejectedReason { get; set; }


    public TaskReportResponse TaskReport { get; set; }

}