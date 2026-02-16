
namespace STOMS.API.Models.RequestModel;

public class AuthSessionFilterRequest
{
    public long? AuthSessionId { get; set; }

    public long? UserId { get; set; }

    public Guid? UserDeviceUid { get; set; }

    public string? RefreshTokenHash { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public string? RevokeReason { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? LastUsedAt { get; set; }

    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
