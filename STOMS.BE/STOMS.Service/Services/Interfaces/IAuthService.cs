using STOMS.Service.BussinessModel;

namespace STOMS.Service.Services.Interfaces;

public interface IAuthService
{
    Task<AuthLoginResultBM> LoginAsync(
        string email,
        string password,
        Guid? deviceUid,
        string? platform,
        string? deviceName,
        string? fcmToken);

    Task<AuthTokensBM> RefreshAsync(string refreshToken, Guid deviceUid);

    Task LogoutAsync(long userId, string refreshToken, Guid deviceUid);

    Task ChangePasswordAsync(long userId, string currentPassword, string newPassword);

    Task ResetPasswordAsync(string email, string newPassword);

    /// <summary>Gửi OTP reset mật khẩu tới email (nếu email tồn tại).</summary>
    Task RequestResetPasswordOtpAsync(string email);

    /// <summary>Xác thực OTP và đặt lại mật khẩu mới.</summary>
    Task ResetPasswordWithOtpAsync(string email, string otp, string newPassword);
}

