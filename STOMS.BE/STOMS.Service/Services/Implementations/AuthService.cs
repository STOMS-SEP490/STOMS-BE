using Microsoft.Extensions.Caching.Memory;
using STOMS.Repository.Models;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;

namespace STOMS.Service.Services.Implementations;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly JwtHelper _jwtHelper;
    private readonly IMemoryCache _cache;
    private readonly IEmailService _emailService;

    public AuthService(
        IUnitOfWork unitOfWork,
        JwtHelper jwtHelper,
        IMemoryCache cache,
        IEmailService emailService)
    {
        _unitOfWork = unitOfWork;
        _jwtHelper = jwtHelper;
        _cache = cache;
        _emailService = emailService;
    }

    public async Task<AuthLoginResultBM> LoginAsync(
        string email,
        string password,
        Guid? deviceUid,
        string? platform,
        string? deviceName,
        string? fcmToken)
    {
        // Email/mật khẩu bắt buộc và định dạng email: API controller đã validate (400).
        email = email.Trim().ToLower();

        var user = await _unitOfWork.UserRepository.GetByEmailAsync(email);

        if (user == null)
            throw new UnauthorizedAuthenticationException("Email hoặc mật khẩu không đúng.");

        if (!user.IsActive || user.LockedAt.HasValue)
            throw new UnauthorizedAuthenticationException("Tài khoản đã bị khóa hoặc không hoạt động.");

        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            throw new UnauthorizedAuthenticationException("Email hoặc mật khẩu không đúng.");

        var actualDeviceUid = deviceUid ?? Guid.NewGuid();
        var now = VietnamTimeHelper.Now();

        var userDevice = await _unitOfWork.UserDeviceRepository.GetByUserAndDeviceUidAsync(
            user.UserId,
            actualDeviceUid);

        if (userDevice == null)
        {
            userDevice = new UserDevice
            {
                UserId = user.UserId,
                DeviceUid = actualDeviceUid,
                Platform = platform ?? "unknown",
                DeviceName = deviceName ?? "unknown",
                FcmToken = fcmToken,
                IsActive = true,
                CreatedAt = now,
                LastSeenAt = now
            };
            await _unitOfWork.UserDeviceRepository.AddAsync(userDevice);
        }
        else
        {
            userDevice.Platform = platform ?? userDevice.Platform;
            userDevice.DeviceName = deviceName ?? userDevice.DeviceName;
            userDevice.FcmToken = fcmToken ?? userDevice.FcmToken;
            userDevice.IsActive = true;
            userDevice.LastSeenAt = now;
            _unitOfWork.UserDeviceRepository.Update(userDevice);
        }

        // Revoke tất cả session active cũ trên cùng device trước khi tạo session mới
        var oldSessions = await _unitOfWork.AuthSessionRepository
            .GetAllActiveByUserDeviceIdAsync(userDevice.UserDeviceId, now);
        foreach (var oldSession in oldSessions)
        {
            oldSession.RevokedAt = now;
            oldSession.RevokeReason = "Đăng nhập lại trên cùng thiết bị";
        }

        var member = await _unitOfWork.MemberRepository.GetByUserIdAsync(user.UserId);
        var memberId = member?.MemberId;
        var teamId = member?.TeamId is > 0 ? member.TeamId : null;
        var memberRoleId = member?.RoleId;
        var claims = BuildUserClaims(user, memberId);

        var accessToken = _jwtHelper.GenerateAccessToken(claims);
        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = tokenHandler.ReadJwtToken(accessToken);
        var accessExpiresAtUtc = jwtToken.ValidTo;
        var accessExpiresAt = VietnamTimeHelper.FromUtc(accessExpiresAtUtc);

        var (refreshToken, refreshExpiresAtUtc) = _jwtHelper.GenerateRefreshToken();
        var refreshExpiresAt = VietnamTimeHelper.FromUtc(refreshExpiresAtUtc);
        var refreshTokenHash = BCrypt.Net.BCrypt.HashPassword(refreshToken);

        var authSession = new AuthSession
        {
            UserId = user.UserId,
            UserDevice = userDevice,
            RefreshTokenHash = refreshTokenHash,
            ExpiresAt = refreshExpiresAt,
            CreatedAt = now,
            LastUsedAt = now
        };

        await _unitOfWork.AuthSessionRepository.AddAsync(authSession);
        await _unitOfWork.SaveChangesAsync();
        await _unitOfWork.AuditLogRepository.AddAuditLogAsync(
            user.UserId,
            (short)AuditEntityType.AuthSession,
            "LOGIN",
            $"Người dùng {user.Email} đã đăng nhập từ thiết bị {userDevice.DeviceName} ({userDevice.Platform})",
            authSession.AuthSessionId
        );
        await _unitOfWork.SaveChangesAsync();

        return new AuthLoginResultBM
        {
            AccessToken = accessToken,
            AccessTokenExpiresAt = accessExpiresAt,
            RefreshToken = refreshToken,
            RefreshTokenExpiresAt = refreshExpiresAt,
            DeviceUid = actualDeviceUid,
            UserId = user.UserId,
            MemberId = memberId,
            Email = user.Email,
            UserRoleId = user.RoleId,
            MemberRoleId = memberRoleId,
            TeamId = teamId
        };
    }

    public async Task<AuthTokensBM> RefreshAsync(string refreshToken, Guid deviceUid)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new ArgumentException("RefreshToken không được rỗng");

        var now = VietnamTimeHelper.Now();

        var session = await _unitOfWork.AuthSessionRepository.GetActiveByDeviceAsync(deviceUid, now);

        if (session == null ||
            !BCrypt.Net.BCrypt.Verify(refreshToken, session.RefreshTokenHash))
        {
            throw new UnauthorizedAuthenticationException("RefreshToken không hợp lệ hoặc đã hết hạn.");
        }

        var user = session.User;
        if (user == null || !user.IsActive || user.LockedAt.HasValue)
        {
            throw new UnauthorizedAuthenticationException("Tài khoản đã bị khóa hoặc không hoạt động.");
        }

        var memberId = await GetMemberIdForUserAsync(user.UserId);
        var claims = BuildUserClaims(user, memberId);

        var accessToken = _jwtHelper.GenerateAccessToken(claims);
        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = tokenHandler.ReadJwtToken(accessToken);
        var accessExpiresAt = jwtToken.ValidTo;

        var (newRefreshToken, newRefreshExpires) = _jwtHelper.GenerateRefreshToken();
        session.RefreshTokenHash = BCrypt.Net.BCrypt.HashPassword(newRefreshToken);
        session.ExpiresAt = VietnamTimeHelper.FromUtc(newRefreshExpires);
        session.LastUsedAt = now;

        await _unitOfWork.SaveChangesAsync();

        return new AuthTokensBM
        {
            AccessToken = accessToken,
            AccessTokenExpiresAt = accessExpiresAt,
            RefreshToken = newRefreshToken,
            RefreshTokenExpiresAt = newRefreshExpires
        };
    }

    public async Task LogoutAsync(long userId, string refreshToken, Guid deviceUid)
    {
        // RefreshToken / DeviceUid: API controller đã validate (400).

        var now = VietnamTimeHelper.Now();

        var session = await _unitOfWork.AuthSessionRepository.GetActiveByUserAndDeviceAsync(
            userId,
            deviceUid,
            now);

        if (session == null ||
            !BCrypt.Net.BCrypt.Verify(refreshToken, session.RefreshTokenHash))
        {
            throw new UnauthorizedAuthenticationException("Phiên đăng nhập không tồn tại hoặc đã hết hạn.");
        }

        session.RevokedAt = now;
        session.RevokeReason = "Người dùng đăng xuất";

        var userDevice = await _unitOfWork.UserDeviceRepository
            .GetByUserAndDeviceUidAsync(userId, deviceUid);
        if (userDevice != null)
        {
            userDevice.IsActive = false;
            userDevice.LastSeenAt = now;
        }

        var user = await _unitOfWork.UserRepository.GetByIdAsync(userId);
        await _unitOfWork.AuditLogRepository.AddAuditLogAsync(
            userId,
            (short)AuditEntityType.AuthSession,
            "LOGOUT",
            $"Người dùng {user?.Email ?? "Unknown"} đã đăng xuất khỏi thiết bị {userDevice?.DeviceName ?? "Unknown"} ({userDevice?.Platform ?? "Unknown"})",
            session.AuthSessionId
        );

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ResetPasswordAsync(string email, string newPassword, long userId)
    {
        // Email / mật khẩu mới: API controller đã validate (400).

        email = email.Trim().ToLower();

        var user = await _unitOfWork.UserRepository.GetByEmailAsync(email);

        if (user == null)
            throw new NotFoundException("Không tìm thấy người dùng với email này.");

        var actionUser = await _unitOfWork.UserRepository.GetByIdAsync(userId);
        if (actionUser == null)
            throw new NotFoundException("Không tìm thấy tài khoản thực hiện thao tác.");

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            throw new ArgumentException("Mật khẩu mới tối thiểu 6 ký tự.");

        if (BCrypt.Net.BCrypt.Verify(newPassword, user.PasswordHash))
            throw new ArgumentException("Mật khẩu mới không được trùng mật khẩu hiện tại.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.UpdatedAt = VietnamTimeHelper.Now();
        _unitOfWork.UserRepository.Update(user);

        // ===== Audit log =====
        var description = $"{actionUser.Email} đã reset mật khẩu cho tài khoản {user.Email}.";
        await _unitOfWork.AuditLogRepository.AddAuditLogAsync(
            actionUser.UserId,
            (short)AuditEntityType.User,
            "RESET_PASSWORD",
            description,
            user.UserId
        );

        await _unitOfWork.SaveChangesAsync();
    }

    private sealed class ResetPasswordOtpEntry
    {
        public string Email { get; set; } = default!;
        public string OtpHash { get; set; } = default!;
        public DateTime ExpiresAt { get; set; }
    }

    private sealed class ResetPasswordSessionEntry
    {
        public string Email { get; set; } = default!;
        public DateTime ExpiresAt { get; set; }
    }

    public async Task RequestResetPasswordOtpAsync(string email)
    {
        // Email: API controller đã validate (400).

        email = email.Trim().ToLower();

        var user = await _unitOfWork.UserRepository.GetByEmailAsync(email);

        if (user == null)
            throw new NotFoundException("Email chưa được đăng ký trong hệ thống.");

        var otpNumber = RandomNumberGenerator.GetInt32(0, 1_000_000);
        var otp = otpNumber.ToString("D6");

        var now = VietnamTimeHelper.Now();
        var expiresAt = now.AddMinutes(10);

        var otpHash = BCrypt.Net.BCrypt.HashPassword(otp);

        var cacheKey = $"resetpwd:{email}";
        var entry = new ResetPasswordOtpEntry
        {
            Email = email,
            OtpHash = otpHash,
            ExpiresAt = expiresAt
        };

        var sent = await _emailService.SendOtpEmailAsync(email, otp, 10);
        if (!sent)
            throw new EmailDeliveryFailedException(
                "Không thể gửi email chứa mã OTP. Vui lòng thử lại sau.");

        _cache.Set(cacheKey, entry, expiresAt - now);

        var description = $"Yêu cầu OTP reset mật khẩu cho email '{email}'.";
        await _unitOfWork.AuditLogRepository.AddAuditLogAsync(
            user.UserId,
            (short)AuditEntityType.User,
            "FORGOT_PASSWORD",
            description,
            user.UserId
        );
        await _unitOfWork.SaveChangesAsync();
    }

    public Task<(string ResetToken, DateTime ResetTokenExpiresAt)> VerifyResetPasswordOtpAsync(
        string email,
        string otp)
    {
        email = email.Trim().ToLower();

        var cacheKey = $"resetpwd:{email}";
        if (!_cache.TryGetValue<ResetPasswordOtpEntry>(cacheKey, out var entry) || entry == null)
            throw new ArgumentException("OTP không hợp lệ hoặc đã hết hạn.");

        var now = VietnamTimeHelper.Now();
        if (entry.ExpiresAt <= now)
        {
            _cache.Remove(cacheKey);
            throw new ArgumentException("OTP không hợp lệ hoặc đã hết hạn.");
        }

        if (!BCrypt.Net.BCrypt.Verify(otp, entry.OtpHash))
            throw new ArgumentException("OTP không hợp lệ hoặc đã hết hạn.");

        _cache.Remove(cacheKey);

        var resetToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var sessionExpiresAt = now.AddMinutes(15);
        var sessionKey = $"resetpwd_session:{resetToken}";
        var session = new ResetPasswordSessionEntry
        {
            Email = email,
            ExpiresAt = sessionExpiresAt
        };
        _cache.Set(sessionKey, session, sessionExpiresAt - now);

        return Task.FromResult((resetToken, sessionExpiresAt));
    }

    public async Task CompleteForgotPasswordResetAsync(string resetToken, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(resetToken))
            throw new ArgumentException("Reset token không được rỗng.");

        resetToken = resetToken.Trim();
        var sessionKey = $"resetpwd_session:{resetToken}";
        if (!_cache.TryGetValue<ResetPasswordSessionEntry>(sessionKey, out var session) || session == null)
            throw new ArgumentException("Yêu cầu đặt lại mật khẩu đã hết hạn.");

        var now = VietnamTimeHelper.Now();
        if (session.ExpiresAt <= now)
        {
            _cache.Remove(sessionKey);
            throw new ArgumentException("Yêu cầu đặt lại mật khẩu đã hết hạn.");
        }

        var email = session.Email;
        var user = await _unitOfWork.UserRepository.GetByEmailAsync(email);

        if (user == null)
            throw new NotFoundException("Không tìm thấy người dùng với email này.");

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            throw new ArgumentException("Mật khẩu mới tối thiểu 6 ký tự.");

        if (BCrypt.Net.BCrypt.Verify(newPassword, user.PasswordHash))
            throw new ArgumentException("Mật khẩu mới không được trùng mật khẩu hiện tại.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.UpdatedAt = now;
        _unitOfWork.UserRepository.Update(user);

        var description = $"Người dùng '{email}' đã đặt lại mật khẩu thành công.";
        await _unitOfWork.AuditLogRepository.AddAuditLogAsync(
            userId: user.UserId,
            entityType: (short)AuditEntityType.User,
            action: "RESET_PASSWORD",
            description: description,
            entityId: user.UserId
        );

        await _unitOfWork.SaveChangesAsync();
        _cache.Remove(sessionKey);
    }

    private async Task<long?> GetMemberIdForUserAsync(long userId)
    {
        var member = await _unitOfWork.MemberRepository.GetByUserIdAsync(userId);
        return member?.MemberId;
    }

    private static List<Claim> BuildUserClaims(User user, long? memberId)
    {
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new Claim("userId", user.UserId.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim("roleId", user.RoleId.ToString())
        };

        if (memberId.HasValue)
        {
            claims.Add(new Claim("memberId", memberId.Value.ToString()));
        }

        return claims;
    }
}

