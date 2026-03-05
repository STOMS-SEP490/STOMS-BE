

namespace STOMS.API.Models.RequestModel;

public class TransactionFilterRequest
{
    public long? TransactionId { get; set; }

    public decimal? Amount { get; set; }

    public string? PaymentImg { get; set; }

    public long? MemberId { get; set; }

    public decimal? FundTotal { get; set; }

    public string? Type { get; set; }

    public long? TaskReportId { get; set; }

    public string? Description { get; set; }

    public string? ApprovalStatus { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public string? RejectedReason { get; set; }


    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class TransactionCreateRequest
{

    public decimal Amount { get; set; }

    public string PaymentImg { get; set; }

    public long MemberId { get; set; }

    public string Type { get; set; }

    public long? TaskReportId { get; set; }

    public string Description { get; set; }

    public string ApprovalStatus { get; set; }


}
public class TransactionUpdateRequest
{


    public string ApprovalStatus { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public string RejectedReason { get; set; }

}