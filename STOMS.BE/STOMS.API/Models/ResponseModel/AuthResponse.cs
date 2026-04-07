namespace STOMS.API.Models.ResponseModel;

public class AuthTokensResponse
{
    public string AccessToken { get; set; }

    public DateTime AccessTokenExpiresAt { get; set; }

    public string RefreshToken { get; set; }

    public DateTime RefreshTokenExpiresAt { get; set; }
}

public class LoginResponse : AuthTokensResponse
{
    /// <summary>UID thiết bị. Nếu FE không gửi thì BE tạo mới; FE cần lưu (localStorage/AsyncStorage) để gửi khi refresh & logout.</summary>
    public Guid DeviceUid { get; set; }

    public long UserId { get; set; }

    public long? MemberId { get; set; }

    public string Email { get; set; }

    public long RoleId { get; set; }

    public long? TeamId { get; set; }
}

public class ValidateTokenResponse
{
    public bool IsValid { get; set; }

    public long? UserId { get; set; }

    public long? MemberId { get; set; }

    public DateTime? ExpiresAt { get; set; }
}

