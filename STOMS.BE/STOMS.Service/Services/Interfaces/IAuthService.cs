using STOMS.Service.BussinessModel;

namespace STOMS.Service.Services.Interfaces;

public interface IAuthService
{
    /// <summary>
    /// Đăng nhập. Nếu user có 2 role khác nhau (UserRoleId != MemberRoleId) thì trả
    /// AuthRoleSelectionRequiredBM thay vì AuthLoginResultBM — FE cần gọi SelectRoleAsync tiếp theo.
    /// Kết quả là một trong hai: AuthLoginResultBM hoặc AuthRoleSelectionRequiredBM.
    /// </summary>
    Task<object> LoginAsync(
        string email,
        string password,
        Guid? deviceUid,
        string? platform,
        string? deviceName,
        string? fcmToken);

    /// <summary>
    /// Hoàn tất đăng nhập khi user có 2 role — chọn role muốn dùng.
    /// Validate loginSessionToken, tạo AuthSession với activeRoleId đã chọn.
    /// </summary>
    Task<AuthLoginResultBM> SelectRoleAsync(
        string loginSessionToken,
        long selectedRoleId,
        Guid? deviceUid,
        string? platform,
        string? deviceName,
        string? fcmToken);

    /// <summary>
    /// Đổi tư cách đang đăng nhập. Cập nhật AuthSession.ActiveRoleId, cấp access token mới.
    /// Refresh token giữ nguyên.
    /// </summary>
    Task<AuthSwitchRoleResultBM> SwitchRoleAsync(
        long userId,
        long targetRoleId,
        Guid deviceUid);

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
