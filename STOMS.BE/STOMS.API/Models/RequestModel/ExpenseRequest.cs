namespace STOMS.API.Models.RequestModel;

using Microsoft.AspNetCore.Http;

public class ExpenseFilterRequest
{
    public long? ExpenseId { get; set; }

    public long? TaskReportId { get; set; }

    public long? TransactionId { get; set; }

    public decimal? Amount { get; set; }

    public string? Description { get; set; }

    //public string? PaymentImg { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public string? RejectReason { get; set; }

    public short? Status { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? StartAt { get; set; }   // từ ngày lọc
    public DateTime? EndAt { get; set; }     // đến ngày


    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class ExpenseCreateRequest
{
    public long? TaskReportId { get; set; } 

    public long? WalletId { get; set; }

    public decimal Amount { get; set; }

    public string? Description { get; set; }

    public IFormFile? PaymentImg { get; set; }
}

public class ExpenseUpdateRequest
{
    public decimal? Amount { get; set; }

    public string? Description { get; set; }

    public IFormFile? PaymentImg { get; set; }
}

public class ExpenseApproveRequest
{
    public long WalletId { get; set; }

    public List<long>? ExpenseIds { get; set; }
}

public class ExpenseRejectRequest
{
    public long ExpenseId { get; set; }

    public string Reason { get; set; }
}

