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

    Task ResetPasswordAsync(string email, string newPassword, long userId);

    /// <summary>Gửi OTP reset mật khẩu tới email (nếu email tồn tại).</summary>
    Task RequestResetPasswordOtpAsync(string email);

    /// <summary>Xác thực OTP; trả về reset token và thời điểm hết hạn (đồng bộ với cache).</summary>
    Task<(string ResetToken, DateTime ResetTokenExpiresAt)> VerifyResetPasswordOtpAsync(string email, string otp);

    /// <summary>Đặt lại mật khẩu bằng reset token (sau khi đã verify OTP).</summary>
    Task CompleteForgotPasswordResetAsync(string resetToken, string newPassword);
}

