using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private static readonly EmailAddressAttribute EmailValidator = new EmailAddressAttribute();

        private readonly IUserService _userService;
        private readonly IAuthService _authService;
        private readonly IMapper _mapper;

        public AuthController(
            IUserService userService,
            IAuthService authService,
            IMapper mapper)
        {
            _userService = userService;
            _authService = authService;
            _mapper = mapper;
        }

        // POST: api/auth/login
        // Trả LoginResponse nếu đăng nhập thẳng,
        // hoặc RoleSelectionRequiredResponse nếu user có 2 role khác nhau.
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            if (request == null)
                return BadRequest(new { message = "Request không hợp lệ" });

            var email = request.Email?.Trim();
            if (string.IsNullOrWhiteSpace(email))
                return BadRequest(new { message = "Cần nhập email" });
            if (!EmailValidator.IsValid(email))
                return BadRequest(new { message = "Email không đúng định dạng" });
            if (string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new { message = "Cần nhập mật khẩu" });

            var result = await _authService.LoginAsync(
                email,
                request.Password,
                request.DeviceUid,
                request.Platform,
                request.DeviceName,
                request.FcmToken);

            // Hai loại kết quả có thể trả về
            if (result is AuthRoleSelectionRequiredBM roleSelection)
            {
                return Ok(new RoleSelectionRequiredResponse
                {
                    NeedsRoleSelection = true,
                    LoginSessionToken = roleSelection.LoginSessionToken,
                    LoginSessionTokenExpiresAt = roleSelection.LoginSessionTokenExpiresAt,
                    UserId = roleSelection.UserId,
                    Email = roleSelection.Email,
                    AvailableRoles = roleSelection.AvailableRoles
                        .Select(r => new AvailableRoleResponse
                        {
                            RoleId = r.RoleId,
                            RoleName = r.RoleName
                        })
                        .ToList()
                });
            }

            var loginResult = (AuthLoginResultBM)result;
            return Ok(MapLoginResponse(loginResult));
        }

        // POST: api/auth/select-role
        // Hoàn tất đăng nhập khi user có 2 role — chọn tư cách muốn dùng.
        [HttpPost("select-role")]
        [AllowAnonymous]
        public async Task<ActionResult<LoginResponse>> SelectRole(SelectRoleRequest request)
        {
            if (request == null)
                return BadRequest(new { message = "Request không hợp lệ" });
            if (string.IsNullOrWhiteSpace(request.LoginSessionToken))
                return BadRequest(new { message = "LoginSessionToken không được rỗng" });
            if (request.SelectedRoleId <= 0)
                return BadRequest(new { message = "SelectedRoleId không hợp lệ" });

            try
            {
                var result = await _authService.SelectRoleAsync(
                    request.LoginSessionToken,
                    request.SelectedRoleId,
                    request.DeviceUid,
                    request.Platform,
                    request.DeviceName,
                    request.FcmToken);

                return Ok(MapLoginResponse(result));
            }
            catch (UnauthorizedAuthenticationException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // POST: api/auth/switch-role
        // Đổi tư cách đang đăng nhập — cấp access token mới, refresh token giữ nguyên.
        [HttpPost("switch-role")]
        [Authorize]
        public async Task<ActionResult<SwitchRoleResponse>> SwitchRole(SwitchRoleRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();

            if (request == null)
                return BadRequest(new { message = "Request không hợp lệ" });
            if (request.TargetRoleId <= 0)
                return BadRequest(new { message = "TargetRoleId không hợp lệ" });
            if (request.DeviceUid == Guid.Empty)
                return BadRequest(new { message = "DeviceUid không được rỗng" });

            try
            {
                var result = await _authService.SwitchRoleAsync(
                    userId.Value,
                    request.TargetRoleId,
                    request.DeviceUid);

                return Ok(new SwitchRoleResponse
                {
                    AccessToken = result.AccessToken,
                    AccessTokenExpiresAt = result.AccessTokenExpiresAt,
                    ActiveRoleId = result.ActiveRoleId
                });
            }
            catch (UnauthorizedAuthenticationException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // POST: api/auth/refresh
        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<ActionResult<AuthTokensResponse>> Refresh(RefreshTokenRequest request)
        {
            if (request == null)
                return BadRequest(new { message = "Request không hợp lệ" });
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                return BadRequest(new { message = "RefreshToken không được rỗng" });
            if (request.DeviceUid == Guid.Empty)
                return BadRequest(new { message = "DeviceUid không được rỗng" });

            var result = await _authService.RefreshAsync(
                request.RefreshToken,
                request.DeviceUid);

            return Ok(new AuthTokensResponse
            {
                AccessToken = result.AccessToken,
                AccessTokenExpiresAt = result.AccessTokenExpiresAt,
                RefreshToken = result.RefreshToken,
                RefreshTokenExpiresAt = result.RefreshTokenExpiresAt
            });
        }

        // POST: api/auth/logout
        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout(LogoutRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();

            if (request == null)
                return BadRequest(new { message = "Request không hợp lệ" });
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                return BadRequest(new { message = "RefreshToken không được rỗng" });
            if (request.DeviceUid == Guid.Empty)
                return BadRequest(new { message = "DeviceUid không được rỗng" });

            await _authService.LogoutAsync(userId.Value, request.RefreshToken, request.DeviceUid);
            return NoContent();
        }

        // POST: api/auth/forgot-password/request-otp
        [HttpPost("forgot-password/request-otp")]
        [AllowAnonymous]
        public async Task<IActionResult> RequestResetPasswordOtp(ForgotPasswordRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email))
                return BadRequest(new { message = "Email không được rỗng" });

            var email = request.Email.Trim();
            if (!EmailValidator.IsValid(email))
                return BadRequest(new { message = "Email không đúng định dạng" });

            await _authService.RequestResetPasswordOtpAsync(email);
            return NoContent();
        }

        // POST: api/auth/forgot-password/otp-verifications
        [HttpPost("forgot-password/otp-verifications")]
        [AllowAnonymous]
        public async Task<ActionResult<ForgotPasswordOtpVerificationResponse>> VerifyForgotPasswordOtp(
            ForgotPasswordOtpVerificationRequest request)
        {
            if (request == null)
                return BadRequest(new { message = "Request không hợp lệ" });

            var email = request.Email?.Trim();
            if (string.IsNullOrWhiteSpace(email))
                return BadRequest(new { message = "Email không được rỗng" });
            if (!EmailValidator.IsValid(email))
                return BadRequest(new { message = "Email không đúng định dạng" });
            if (string.IsNullOrWhiteSpace(request.Otp))
                return BadRequest(new { message = "OTP không được rỗng" });

            var (resetToken, resetTokenExpiresAt) = await _authService.VerifyResetPasswordOtpAsync(
                email, request.Otp.Trim());

            return Ok(new ForgotPasswordOtpVerificationResponse
            {
                ResetToken = resetToken,
                ResetTokenExpiresAt = resetTokenExpiresAt
            });
        }

        // POST: api/auth/forgot-password/completions
        [HttpPost("forgot-password/completions")]
        [AllowAnonymous]
        public async Task<IActionResult> CompleteForgotPasswordReset(ForgotPasswordCompletionRequest request)
        {
            if (request == null)
                return BadRequest(new { message = "Request không hợp lệ" });
            if (string.IsNullOrWhiteSpace(request.ResetToken))
                return BadRequest(new { message = "Reset token không được rỗng" });
            if (string.IsNullOrWhiteSpace(request.NewPassword) ||
                string.IsNullOrWhiteSpace(request.ConfirmPassword))
                return BadRequest(new { message = "Mật khẩu mới không được rỗng" });
            if (request.NewPassword != request.ConfirmPassword)
                return BadRequest(new { message = "Mật khẩu mới và nhập lại mật khẩu không khớp" });
            if (request.NewPassword.Length < 6)
                return BadRequest(new { message = "Mật khẩu mới tối thiểu 6 ký tự." });

            await _authService.CompleteForgotPasswordResetAsync(
                request.ResetToken, request.NewPassword);

            return NoContent();
        }

        // PUT: api/auth/reset-password
        [HttpPut("reset-password")]
        [Authorize(Roles = "1")]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            if (request == null)
                return BadRequest(new { message = "Request không hợp lệ" });

            var email = request.Email?.Trim();
            if (string.IsNullOrWhiteSpace(email))
                return BadRequest(new { message = "Email không được rỗng" });
            if (!EmailValidator.IsValid(email))
                return BadRequest(new { message = "Email không đúng định dạng" });
            if (string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest(new { message = "Mật khẩu mới không được rỗng" });
            if (request.NewPassword.Length < 6)
                return BadRequest(new { message = "Mật khẩu mới tối thiểu 6 ký tự." });

            await _authService.ResetPasswordAsync(email, request.NewPassword, userId.Value);
            return NoContent();
        }

        // GET: api/auth/profile
        [HttpGet("profile")]
        [Authorize]
        public async Task<ActionResult<UserResponse>> GetProfile()
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();

            var user = await _userService.GetByIdAsync(userId.Value, includeDetails: true);
            if (user == null)
                return NotFound();

            return Ok(_mapper.Map<UserResponse>(user));
        }

        // POST: api/auth/validate-token
        [HttpPost("validate-token")]
        [Authorize]
        public ActionResult<ValidateTokenResponse> ValidateToken()
        {
            var userId = GetUserIdFromClaims();
            var memberId = GetMemberIdFromClaims();

            DateTime? expiresAt = null;
            var authHeader = Request.Headers["Authorization"].ToString();
            if (!string.IsNullOrWhiteSpace(authHeader) &&
                authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                var token = authHeader["Bearer ".Length..].Trim();
                var handler = new JwtSecurityTokenHandler();
                if (handler.CanReadToken(token))
                    expiresAt = handler.ReadJwtToken(token).ValidTo;
            }

            return Ok(new ValidateTokenResponse
            {
                IsValid = true,
                UserId = userId,
                MemberId = memberId,
                ExpiresAt = expiresAt
            });
        }

        // ─── Private helpers ──────────────────────────────────────────────────

        private static LoginResponse MapLoginResponse(AuthLoginResultBM bm) => new()
        {
            AccessToken = bm.AccessToken,
            AccessTokenExpiresAt = bm.AccessTokenExpiresAt,
            RefreshToken = bm.RefreshToken,
            RefreshTokenExpiresAt = bm.RefreshTokenExpiresAt,
            DeviceUid = bm.DeviceUid,
            UserId = bm.UserId,
            MemberId = bm.MemberId,
            Email = bm.Email,
            UserRoleId = bm.UserRoleId,
            MemberRoleId = bm.MemberRoleId,
            ActiveRoleId = bm.ActiveRoleId,
            TeamId = bm.TeamId
        };

        private long? GetUserIdFromClaims()
        {
            var claim = User.FindFirst("userId") ??
                        User.FindFirst(ClaimTypes.NameIdentifier) ??
                        User.FindFirst(JwtRegisteredClaimNames.Sub);
            return claim != null && long.TryParse(claim.Value, out var id) ? id : null;
        }

        private long? GetMemberIdFromClaims()
        {
            var claim = User.FindFirst("memberId");
            return claim != null && long.TryParse(claim.Value, out var id) ? id : null;
        }
    }
}
