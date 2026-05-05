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
    /// <summary>UID thiết bị. FE cần lưu để gửi khi refresh & logout.</summary>
    public Guid DeviceUid { get; set; }

    public long UserId { get; set; }

    public long? MemberId { get; set; }

    public string Email { get; set; }

    /// <summary>Role gốc của user (User.RoleId).</summary>
    public long UserRoleId { get; set; }

    /// <summary>Role nghiệp vụ của member (chỉ có khi UserRoleId = 4 hoặc 5).</summary>
    public long? MemberRoleId { get; set; }

    /// <summary>Role đang active trong token (roleId claim). Dùng để FE biết đang đăng nhập với tư cách nào.</summary>
    public long ActiveRoleId { get; set; }

    public long? TeamId { get; set; }
}

/// <summary>
/// Trả về khi user có 2 role khác nhau (UserRoleId != MemberRoleId).
/// FE hiển thị màn chọn role, sau đó gọi POST /api/auth/select-role với loginSessionToken.
/// </summary>
public class RoleSelectionRequiredResponse
{
    /// <summary>Luôn = true để FE phân biệt với LoginResponse.</summary>
    public bool NeedsRoleSelection { get; set; } = true;

    /// <summary>Short-lived token (5 phút) dùng cho bước select-role.</summary>
    public string LoginSessionToken { get; set; }

    public DateTime LoginSessionTokenExpiresAt { get; set; }

    public long UserId { get; set; }

    public string Email { get; set; }

    public List<AvailableRoleResponse> AvailableRoles { get; set; }
}

public class AvailableRoleResponse
{
    public long RoleId { get; set; }
    public string RoleName { get; set; }
}

/// <summary>Kết quả sau khi switch-role — chỉ trả access token mới, refresh token giữ nguyên.</summary>
public class SwitchRoleResponse
{
    public string AccessToken { get; set; }
    public DateTime AccessTokenExpiresAt { get; set; }

    /// <summary>Role đang active sau khi switch.</summary>
    public long ActiveRoleId { get; set; }
}

public class ValidateTokenResponse
{
    public bool IsValid { get; set; }

    public long? UserId { get; set; }

    public long? MemberId { get; set; }

    public DateTime? ExpiresAt { get; set; }
}

/// <summary>Kết quả sau khi OTP hợp lệ; dùng ResetToken ở bước đặt mật khẩu.</summary>
public class ForgotPasswordOtpVerificationResponse
{
    public string ResetToken { get; set; } = default!;

    public DateTime ResetTokenExpiresAt { get; set; }
}

