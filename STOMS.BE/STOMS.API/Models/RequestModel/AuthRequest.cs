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

public class RefreshTokenRequest
{
    public string RefreshToken { get; set; }

    public Guid DeviceUid { get; set; }
}

public class LogoutRequest
{
    public string RefreshToken { get; set; }

    public Guid DeviceUid { get; set; }
}

public class ChangePasswordRequest
{
    public string CurrentPassword { get; set; }

    public string NewPassword { get; set; }
}

public class ForgotPasswordRequest
{
    public string Email { get; set; }

}

public class ForgotPasswordConfirmRequest
{
    public string Email { get; set; }

    public string Otp { get; set; }

    public string NewPassword { get; set; }

    public string ConfirmPassword { get; set; }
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

