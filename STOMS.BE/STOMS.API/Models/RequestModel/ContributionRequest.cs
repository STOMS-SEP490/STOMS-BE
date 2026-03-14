namespace STOMS.API.Models.RequestModel;

using Microsoft.AspNetCore.Http;

public class ContributionFilterRequest
{
    public long? ContributionId { get; set; }

    public long? MemberId { get; set; }

    public long? TransactionId { get; set; }

    public decimal? Amount { get; set; }

    public string? Description { get; set; }

    public string? PaymentImg { get; set; }

    public DateTime? CreatedAt { get; set; }

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class ContributionCreateRequest
{
    public long MemberId { get; set; }

    public long TransactionId { get; set; }

    public decimal Amount { get; set; }

    public string? Description { get; set; }

    public string? PaymentImg { get; set; }
}

public class ContributionUpdateRequest
{
    public decimal? Amount { get; set; }

    public string? Description { get; set; }

    public string? PaymentImg { get; set; }
}

public class ContributionSubmitRequest
{
    public decimal Amount { get; set; }

    public string? Description { get; set; }

    public IFormFile PaymentImg { get; set; }
}

