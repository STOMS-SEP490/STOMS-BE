using Microsoft.Extensions.Caching.Memory;
using STOMS.Repository.Models;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System.IdentityModel.Tokens.Jwt;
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

    // ─── Login ────────────────────────────────────────────────────────────────

    public async Task<object> LoginAsync(
        string email,
        string password,
        Guid? deviceUid,
        string? platform,
        string? deviceName,
        string? fcmToken)
    {
        email = email.Trim().ToLower();

        var user = await _unitOfWork.UserRepository.GetByEmailAsync(email);
        if (user == null)
            throw new UnauthorizedAuthenticationException("Email hoặc mật khẩu không đúng.");

        if (!user.IsActive || user.LockedAt.HasValue)
            throw new UnauthorizedAuthenticationException("Tài khoản đã bị khóa hoặc không hoạt động.");

        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            throw new UnauthorizedAuthenticationException("Email hoặc mật khẩu không đúng.");

        var member = await _unitOfWork.MemberRepository.GetByUserIdAsync(user.UserId);
        var memberRoleId = member?.RoleId;

        // ── Xác định activeRoleId và có cần chọn role không ──────────────────
        // Trường hợp 1: UserRoleId = 4 hoặc 5 → ưu tiên memberRoleId, login thẳng
        // Trường hợp 2: Có memberRoleId (4/5) VÀ khác UserRoleId → cần chọn role
        // Trường hợp 3: Chỉ có 1 role → login thẳng với UserRoleId

        bool isTeacherOrTa = user.RoleId == (short)StaffRole.Teacher ||
                             user.RoleId == (short)StaffRole.Ta;

        bool hasTwoDistinctRoles = memberRoleId.HasValue &&
                                   memberRoleId.Value != user.RoleId;

        if (!isTeacherOrTa && hasTwoDistinctRoles)
        {
            // Cần chọn role — trả loginSessionToken, không tạo AuthSession
            return await BuildRoleSelectionResultAsync(user, memberRoleId!.Value);
        }

        // Login thẳng
        long activeRoleId = isTeacherOrTa
            ? (memberRoleId ?? user.RoleId)   // ưu tiên memberRoleId nếu có
            : user.RoleId;

        return await CreateSessionAndBuildResultAsync(
            user, member, activeRoleId, deviceUid, platform, deviceName, fcmToken);
    }

    // ─── Select Role (sau khi login trả needsRoleSelection) ──────────────────

    public async Task<AuthLoginResultBM> SelectRoleAsync(
        string loginSessionToken,
        long selectedRoleId,
        Guid? deviceUid,
        string? platform,
        string? deviceName,
        string? fcmToken)
    {
        var cacheKey = $"login_session:{loginSessionToken}";
        if (!_cache.TryGetValue<LoginSessionEntry>(cacheKey, out var entry) || entry == null)
            throw new UnauthorizedAuthenticationException("Phiên chọn role không hợp lệ hoặc đã hết hạn.");

        var now = VietnamTimeHelper.Now();
        if (entry.ExpiresAt <= now)
        {
            _cache.Remove(cacheKey);
            throw new UnauthorizedAuthenticationException("Phiên chọn role đã hết hạn. Vui lòng đăng nhập lại.");
        }

        if (!entry.AvailableRoleIds.Contains(selectedRoleId))
            throw new ArgumentException("Role không hợp lệ hoặc không thuộc tài khoản này.");

        _cache.Remove(cacheKey);

        var user = await _unitOfWork.UserRepository.GetByIdAsync(entry.UserId);
        if (user == null || !user.IsActive || user.LockedAt.HasValue)
            throw new UnauthorizedAuthenticationException("Tài khoản đã bị khóa hoặc không hoạt động.");

        var member = await _unitOfWork.MemberRepository.GetByUserIdAsync(user.UserId);

        return await CreateSessionAndBuildResultAsync(
            user, member, selectedRoleId, deviceUid, platform, deviceName, fcmToken);
    }

    // ─── Switch Role (đổi tư cách khi đang đăng nhập) ────────────────────────

    public async Task<AuthSwitchRoleResultBM> SwitchRoleAsync(
        long userId,
        long targetRoleId,
        Guid deviceUid)
    {
        var user = await _unitOfWork.UserRepository.GetByIdAsync(userId);
        if (user == null || !user.IsActive || user.LockedAt.HasValue)
            throw new UnauthorizedAuthenticationException("Tài khoản đã bị khóa hoặc không hoạt động.");

        var member = await _unitOfWork.MemberRepository.GetByUserIdAsync(userId);
        var memberRoleId = member?.RoleId;

        // Validate targetRoleId thuộc availableRoles của user
        var availableRoles = GetAvailableRoleIds(user.RoleId, memberRoleId);
        if (!availableRoles.Contains(targetRoleId))
            throw new ArgumentException("Role không hợp lệ hoặc không thuộc tài khoản này.");

        var now = VietnamTimeHelper.Now();

        // Cập nhật AuthSession.ActiveRoleId
        var session = await _unitOfWork.AuthSessionRepository
            .GetActiveByUserAndDeviceAsync(userId, deviceUid, now);
        if (session == null)
            throw new UnauthorizedAuthenticationException("Phiên đăng nhập không tồn tại hoặc đã hết hạn.");

        session.ActiveRoleId = (short)targetRoleId;
        session.LastUsedAt = now;

        await _unitOfWork.SaveChangesAsync();

        // Cấp access token mới với activeRoleId mới — refresh token giữ nguyên
        var claims = BuildUserClaims(user, member?.MemberId, memberRoleId, targetRoleId);
        var accessToken = _jwtHelper.GenerateAccessToken(claims);
        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = tokenHandler.ReadJwtToken(accessToken);
        var accessExpiresAt = VietnamTimeHelper.FromUtc(jwtToken.ValidTo);

        return new AuthSwitchRoleResultBM
        {
            AccessToken = accessToken,
            AccessTokenExpiresAt = accessExpiresAt,
            ActiveRoleId = targetRoleId
        };
    }

    // ─── Refresh ──────────────────────────────────────────────────────────────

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
            throw new UnauthorizedAuthenticationException("Tài khoản đã bị khóa hoặc không hoạt động.");

        var member = await _unitOfWork.MemberRepository.GetByUserIdAsync(user.UserId);
        var memberRoleId = member?.RoleId;

        // Đọc activeRoleId từ session — giữ đúng role đang active
        var activeRoleId = session.ActiveRoleId > 0
            ? (long)session.ActiveRoleId
            : user.RoleId;

        var claims = BuildUserClaims(user, member?.MemberId, memberRoleId, activeRoleId);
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

    // ─── Logout ───────────────────────────────────────────────────────────────

    public async Task LogoutAsync(long userId, string refreshToken, Guid deviceUid)
    {
        var now = VietnamTimeHelper.Now();

        var session = await _unitOfWork.AuthSessionRepository.GetActiveByUserAndDeviceAsync(
            userId, deviceUid, now);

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

    // ─── Password management ──────────────────────────────────────────────────

    public async Task ResetPasswordAsync(string email, string newPassword, long userId)
    {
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

        await _unitOfWork.AuditLogRepository.AddAuditLogAsync(
            actionUser.UserId,
            (short)AuditEntityType.User,
            "RESET_PASSWORD",
            $"{actionUser.Email} đã reset mật khẩu cho tài khoản {user.Email}.",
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
        email = email.Trim().ToLower();

        var user = await _unitOfWork.UserRepository.GetByEmailAsync(email);
        if (user == null)
            throw new NotFoundException("Email chưa được đăng ký trong hệ thống.");

        var otpNumber = RandomNumberGenerator.GetInt32(0, 1_000_000);
        var otp = otpNumber.ToString("D6");

        var now = VietnamTimeHelper.Now();
        var expiresAt = now.AddMinutes(10);
        var otpHash = BCrypt.Net.BCrypt.HashPassword(otp);

        var sent = await _emailService.SendOtpEmailAsync(email, otp, 10);
        if (!sent)
            throw new EmailDeliveryFailedException(
                "Không thể gửi email chứa mã OTP. Vui lòng thử lại sau.");

        _cache.Set($"resetpwd:{email}", new ResetPasswordOtpEntry
        {
            Email = email,
            OtpHash = otpHash,
            ExpiresAt = expiresAt
        }, expiresAt - now);

        await _unitOfWork.AuditLogRepository.AddAuditLogAsync(
            user.UserId,
            (short)AuditEntityType.User,
            "FORGOT_PASSWORD",
            $"Yêu cầu OTP reset mật khẩu cho email '{email}'.",
            user.UserId
        );
        await _unitOfWork.SaveChangesAsync();
    }

    public Task<(string ResetToken, DateTime ResetTokenExpiresAt)> VerifyResetPasswordOtpAsync(
        string email, string otp)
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
        _cache.Set($"resetpwd_session:{resetToken}", new ResetPasswordSessionEntry
        {
            Email = email,
            ExpiresAt = sessionExpiresAt
        }, sessionExpiresAt - now);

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

        var user = await _unitOfWork.UserRepository.GetByEmailAsync(session.Email);
        if (user == null)
            throw new NotFoundException("Không tìm thấy người dùng với email này.");

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            throw new ArgumentException("Mật khẩu mới tối thiểu 6 ký tự.");

        if (BCrypt.Net.BCrypt.Verify(newPassword, user.PasswordHash))
            throw new ArgumentException("Mật khẩu mới không được trùng mật khẩu hiện tại.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.UpdatedAt = now;
        _unitOfWork.UserRepository.Update(user);

        await _unitOfWork.AuditLogRepository.AddAuditLogAsync(
            userId: user.UserId,
            entityType: (short)AuditEntityType.User,
            action: "RESET_PASSWORD",
            description: $"Người dùng '{session.Email}' đã đặt lại mật khẩu thành công.",
            entityId: user.UserId
        );

        await _unitOfWork.SaveChangesAsync();
        _cache.Remove(sessionKey);
    }

    // ─── Private helpers ──────────────────────────────────────────────────────

    /// <summary>Cache entry cho bước chọn role sau login.</summary>
    private sealed class LoginSessionEntry
    {
        public long UserId { get; set; }
        public DateTime ExpiresAt { get; set; }
        public List<long> AvailableRoleIds { get; set; } = new();
    }

    /// <summary>Tính danh sách role user được phép dùng.</summary>
    private static List<long> GetAvailableRoleIds(long userRoleId, long? memberRoleId)
    {
        var roles = new List<long> { userRoleId };
        if (memberRoleId.HasValue && memberRoleId.Value != userRoleId)
            roles.Add(memberRoleId.Value);
        return roles;
    }

    /// <summary>Tạo loginSessionToken và trả AuthRoleSelectionRequiredBM.</summary>
    private Task<AuthRoleSelectionRequiredBM> BuildRoleSelectionResultAsync(User user, long memberRoleId)
    {
        var availableRoleIds = GetAvailableRoleIds(user.RoleId, memberRoleId);

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var now = VietnamTimeHelper.Now();
        var expiresAt = now.AddMinutes(5);

        _cache.Set($"login_session:{token}", new LoginSessionEntry
        {
            UserId = user.UserId,
            ExpiresAt = expiresAt,
            AvailableRoleIds = availableRoleIds
        }, expiresAt - now);

        var roleNames = new Dictionary<long, string>
        {
            { 1, "Quản lý" },
            { 2, "Trưởng nhóm" },
            { 3, "Điều phối viên" },
            { 4, "Giảng viên" },
            { 5, "Sinh viên" },
            { 6, "Giám sát thiết bị" }
        };

        return Task.FromResult(new AuthRoleSelectionRequiredBM
        {
            LoginSessionToken = token,
            LoginSessionTokenExpiresAt = expiresAt,
            UserId = user.UserId,
            Email = user.Email,
            AvailableRoles = availableRoleIds
                .Select(r => new AvailableRoleBM
                {
                    RoleId = r,
                    RoleName = roleNames.GetValueOrDefault(r, "Unknown")
                })
                .ToList()
        });
    }

    /// <summary>Tạo AuthSession + build AuthLoginResultBM đầy đủ.</summary>
    private async Task<AuthLoginResultBM> CreateSessionAndBuildResultAsync(
        User user,
        Member? member,
        long activeRoleId,
        Guid? deviceUid,
        string? platform,
        string? deviceName,
        string? fcmToken)
    {
        var actualDeviceUid = deviceUid ?? Guid.NewGuid();
        var now = VietnamTimeHelper.Now();

        // Upsert UserDevice
        var userDevice = await _unitOfWork.UserDeviceRepository
            .GetByUserAndDeviceUidAsync(user.UserId, actualDeviceUid);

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

        // Revoke session cũ trên cùng device
        var oldSessions = await _unitOfWork.AuthSessionRepository
            .GetAllActiveByUserDeviceIdAsync(userDevice.UserDeviceId, now);
        foreach (var old in oldSessions)
        {
            old.RevokedAt = now;
            old.RevokeReason = "Đăng nhập lại trên cùng thiết bị";
        }

        // Build token
        var memberRoleId = member?.RoleId;
        var claims = BuildUserClaims(user, member?.MemberId, memberRoleId, activeRoleId);
        var accessToken = _jwtHelper.GenerateAccessToken(claims);
        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = tokenHandler.ReadJwtToken(accessToken);
        var accessExpiresAt = VietnamTimeHelper.FromUtc(jwtToken.ValidTo);

        var (refreshToken, refreshExpiresAtUtc) = _jwtHelper.GenerateRefreshToken();
        var refreshExpiresAt = VietnamTimeHelper.FromUtc(refreshExpiresAtUtc);

        // Tạo AuthSession với activeRoleId
        var authSession = new AuthSession
        {
            UserId = user.UserId,
            UserDevice = userDevice,
            ActiveRoleId = (short)activeRoleId,
            RefreshTokenHash = BCrypt.Net.BCrypt.HashPassword(refreshToken),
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
            $"Người dùng {user.Email} đã đăng nhập từ thiết bị {userDevice.DeviceName} ({userDevice.Platform}) với role {activeRoleId}",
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
            MemberId = member?.MemberId,
            Email = user.Email,
            UserRoleId = user.RoleId,
            MemberRoleId = memberRoleId,
            ActiveRoleId = activeRoleId,
            TeamId = member?.TeamId is > 0 ? member.TeamId : null
        };
    }

    /// <summary>
    /// Build JWT claims. roleId = activeRoleId (dùng cho [Authorize(Roles)]).
    /// userRoleId = User.RoleId gốc. memberRoleId = Member.RoleId nếu có.
    /// </summary>
    private static List<Claim> BuildUserClaims(
        User user,
        long? memberId,
        long? memberRoleId,
        long activeRoleId)
    {
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new Claim("userId",     user.UserId.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim("roleId",     activeRoleId.ToString()),   // active role → dùng cho [Authorize(Roles)]
            new Claim("userRoleId", user.RoleId.ToString()),    // user role gốc
        };

        if (memberId.HasValue)
            claims.Add(new Claim("memberId", memberId.Value.ToString()));

        if (memberRoleId.HasValue)
            claims.Add(new Claim("memberRoleId", memberRoleId.Value.ToString()));

        return claims;
    }

    private async Task<long?> GetMemberIdForUserAsync(long userId)
    {
        var member = await _unitOfWork.MemberRepository.GetByUserIdAsync(userId);
        return member?.MemberId;
    }
}
