namespace STOMS.API.Models.RequestModel;

public class LoginRequest
{
    public string Email { get; set; }

    public string Password { get; set; }

    /// <summary>UID thiết bị (để quản lý AuthSession theo UserDevice).</summary>
    public Guid? DeviceUid { get; set; }

    /// <summary>FE/Mobile tự điền, ví dụ: "Web", "iOS", "Android".</summary>
    public string? Platform { get; set; }

    /// <summary>FE/Mobile tự điền, tên hiển thị thiết bị (vd: "iPhone 14", "Chrome").</summary>
    public string? DeviceName { get; set; }

    /// <summary>Token FCM từ Firebase (mobile), dùng cho push notification.</summary>
    public string? FcmToken { get; set; }
}

/// <summary>Body cho POST /api/auth/select-role — hoàn tất đăng nhập khi có 2 role.</summary>
public class SelectRoleRequest
{
    /// <summary>Token nhận được từ login response khi needsRoleSelection = true.</summary>
    public string LoginSessionToken { get; set; }

    /// <summary>RoleId user muốn đăng nhập với tư cách đó.</summary>
    public long SelectedRoleId { get; set; }

    public Guid? DeviceUid { get; set; }
    public string? Platform { get; set; }
    public string? DeviceName { get; set; }
    public string? FcmToken { get; set; }
}

/// <summary>Body cho POST /api/auth/switch-role — đổi tư cách khi đang đăng nhập.</summary>
public class SwitchRoleRequest
{
    /// <summary>RoleId muốn chuyển sang.</summary>
    public long TargetRoleId { get; set; }

    /// <summary>DeviceUid của thiết bị đang đăng nhập (để xác định đúng AuthSession).</summary>
    public Guid DeviceUid { get; set; }
}

public class RefreshTokenRequest
{
    public string RefreshToken { get; set; }

    public Guid DeviceUid { get; set; }
}

public class LogoutRequest
{
    public string? RefreshToken { get; set; }

    public Guid DeviceUid { get; set; }
}

public class ForgotPasswordRequest
{
    public string? Email { get; set; }
}

/// <summary>Xác minh OTP (bước 2 luồng quên mật khẩu).</summary>
public class ForgotPasswordOtpVerificationRequest
{
    public string? Email { get; set; }

    public string? Otp { get; set; }
}

/// <summary>Đặt lại mật khẩu bằng reset token (bước 3, sau khi verify OTP).</summary>
public class ForgotPasswordCompletionRequest
{
    public string? ResetToken { get; set; }

    public string? NewPassword { get; set; }

    public string? ConfirmPassword { get; set; }
}

public class ResetPasswordRequest
{
    public string Email { get; set; }

    public string NewPassword { get; set; }
}

public class ValidateTokenRequest
{
    public string Token { get; set; }
}

