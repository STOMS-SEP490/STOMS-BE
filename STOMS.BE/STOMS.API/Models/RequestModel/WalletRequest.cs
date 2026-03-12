namespace STOMS.API.Models.RequestModel;

public class WalletFilterRequest
{
    public long? WalletId { get; set; }

    public long? MemberId { get; set; }

    public string? WalletName { get; set; }

    public decimal? Balance { get; set; }

    public string? Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class WalletCreateRequest
{
    public long MemberId { get; set; }

    public string WalletName { get; set; }

    public decimal Balance { get; set; }

    public string? Description { get; set; }
}

public class WalletUpdateRequest
{
    public string WalletName { get; set; }

    public decimal Balance { get; set; }

    public string? Description { get; set; }
}

