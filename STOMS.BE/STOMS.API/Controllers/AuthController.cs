using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private static readonly EmailAddressAttribute EmailValidator = new EmailAddressAttribute();

        private readonly IUserService _userService;
        private readonly IAuditLogService _auditLogService;
        private readonly IAuthService _authService;
        private readonly IMapper _mapper;

        public AuthController(
            IUserService userService,
            IAuditLogService auditLogService,
            IAuthService authService,
            IMapper mapper)
        {
            _userService = userService;
            _auditLogService = auditLogService;
            _authService = authService;
            _mapper = mapper;
        }

        // POST: api/auth/login
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
        {
            if (request == null)
                return BadRequest("Request không hợp lệ");

            var email = request.Email?.Trim();
            if (string.IsNullOrWhiteSpace(email))
                return BadRequest("Cần nhập email");
            if (!EmailValidator.IsValid(email))
                return BadRequest("Email không đúng định dạng");
            if (string.IsNullOrWhiteSpace(request.Password))
                return BadRequest("Cần nhập mật khẩu");

            var result = await _authService.LoginAsync(
                email,
                request.Password,
                request.DeviceUid,
                request.Platform,
                request.DeviceName,
                request.FcmToken);

            var response = new LoginResponse
            {
                AccessToken = result.AccessToken,
                AccessTokenExpiresAt = result.AccessTokenExpiresAt,
                RefreshToken = result.RefreshToken,
                RefreshTokenExpiresAt = result.RefreshTokenExpiresAt,
                DeviceUid = result.DeviceUid,
                UserId = result.UserId,
                MemberId = result.MemberId,
                Email = result.Email,
                UserRoleId = result.UserRoleId,
                MemberRoleId = result.MemberRoleId,
                TeamId = result.TeamId
            };

            return Ok(response);
        }

        // POST: api/auth/refresh
        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<ActionResult<AuthTokensResponse>> Refresh(RefreshTokenRequest request)
        {
            if (request == null)
                return BadRequest("Request không hợp lệ");

            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                return BadRequest("RefreshToken không được rỗng");
            if (request.DeviceUid == Guid.Empty)
                return BadRequest("DeviceUid không được rỗng");

            var result = await _authService.RefreshAsync(
                request.RefreshToken,
                request.DeviceUid);

            var response = new AuthTokensResponse
            {
                AccessToken = result.AccessToken,
                AccessTokenExpiresAt = result.AccessTokenExpiresAt,
                RefreshToken = result.RefreshToken,
                RefreshTokenExpiresAt = result.RefreshTokenExpiresAt
            };

            return Ok(response);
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
                return BadRequest("Request không hợp lệ");

            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                return BadRequest("RefreshToken không được rỗng");
            if (request.DeviceUid == Guid.Empty)
                return BadRequest("DeviceUid không được rỗng");

            await _authService.LogoutAsync(
                userId.Value,
                request.RefreshToken,
                request.DeviceUid);

            return NoContent();
        }

        // POST: api/auth/forgot-password/request-otp
        [HttpPost("forgot-password/request-otp")]
        [AllowAnonymous]
        public async Task<IActionResult> RequestResetPasswordOtp(ForgotPasswordRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email))
                return BadRequest("Email không được rỗng");

            var email = request.Email.Trim();
            if (!EmailValidator.IsValid(email))
                return BadRequest("Email không đúng định dạng");

            await _authService.RequestResetPasswordOtpAsync(email);
            return NoContent();
        }

        // POST: api/auth/forgot-password/otp-verifications — xác minh OTP, trả reset token (một lần dùng, có hạn).
        [HttpPost("forgot-password/otp-verifications")]
        [AllowAnonymous]
        public async Task<ActionResult<ForgotPasswordOtpVerificationResponse>> VerifyForgotPasswordOtp(
            ForgotPasswordOtpVerificationRequest request)
        {
            if (request == null)
                return BadRequest("Request không hợp lệ");

            var email = request.Email?.Trim();
            if (string.IsNullOrWhiteSpace(email))
                return BadRequest("Email không được rỗng");
            if (!EmailValidator.IsValid(email))
                return BadRequest("Email không đúng định dạng");
            if (string.IsNullOrWhiteSpace(request.Otp))
                return BadRequest("OTP không được rỗng");

            var (resetToken, resetTokenExpiresAt) = await _authService.VerifyResetPasswordOtpAsync(
                email,
                request.Otp.Trim());
            var response = new ForgotPasswordOtpVerificationResponse
            {
                ResetToken = resetToken,
                ResetTokenExpiresAt = resetTokenExpiresAt
            };
            return Ok(response);
        }

        // POST: api/auth/forgot-password/completions — đặt lại mật khẩu bằng reset token (không dùng JWT manager).
        [HttpPost("forgot-password/completions")]
        [AllowAnonymous]
        public async Task<IActionResult> CompleteForgotPasswordReset(ForgotPasswordCompletionRequest request)
        {
            if (request == null)
                return BadRequest("Request không hợp lệ");

            if (string.IsNullOrWhiteSpace(request.ResetToken))
                return BadRequest("Reset token không được rỗng");
            if (string.IsNullOrWhiteSpace(request.NewPassword) ||
                string.IsNullOrWhiteSpace(request.ConfirmPassword))
            {
                return BadRequest("Mật khẩu mới không được rỗng");
            }

            if (request.NewPassword != request.ConfirmPassword)
                return BadRequest("Mật khẩu mới và nhập lại mật khẩu không khớp");
            if (request.NewPassword.Length < 6)
                return BadRequest("Mật khẩu mới tối thiểu 6 ký tự.");

            await _authService.CompleteForgotPasswordResetAsync(
                request.ResetToken,
                request.NewPassword);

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
                return BadRequest("Request không hợp lệ");

            var email = request.Email?.Trim();
            if (string.IsNullOrWhiteSpace(email))
                return BadRequest("Email không được rỗng");
            if (!EmailValidator.IsValid(email))
                return BadRequest("Email không đúng định dạng");
            if (string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest("Mật khẩu mới không được rỗng");
            if (request.NewPassword.Length < 6)
                return BadRequest("Mật khẩu mới tối thiểu 6 ký tự.");

            await _authService.ResetPasswordAsync(
                email,
                request.NewPassword,
                userId.Value);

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

            var response = _mapper.Map<UserResponse>(user);
            return Ok(response);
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
                var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
                if (handler.CanReadToken(token))
                {
                    var jwt = handler.ReadJwtToken(token);
                    expiresAt = jwt.ValidTo;
                }
            }

            var response = new ValidateTokenResponse
            {
                IsValid = true,
                UserId = userId,
                MemberId = memberId,
                ExpiresAt = expiresAt
            };

            return Ok(response);
        }

        // GET: api/auth/audit-logs
        [HttpGet("audit-logs")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<PagedResponse<AuditLogResponse>>> GetAuditLogs([FromQuery] AuditLogFilterRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();

            request.UserId = userId;

            var filter = _mapper.Map<AuditLogBM>(request);
            var paged = await _auditLogService.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            var response = _mapper.Map<PagedResponse<AuditLogResponse>>(paged);
            return Ok(response);
        }

        private long? GetUserIdFromClaims()
        {
            var userIdClaim = User.FindFirst("userId") ??
                              User.FindFirst(ClaimTypes.NameIdentifier) ??
                              User.FindFirst(JwtRegisteredClaimNames.Sub);

            if (userIdClaim == null)
                return null;

            return long.TryParse(userIdClaim.Value, out var id) ? id : null;
        }

        private long? GetMemberIdFromClaims()
        {
            var memberClaim = User.FindFirst("memberId");
            if (memberClaim == null)
                return null;

            return long.TryParse(memberClaim.Value, out var id) ? id : null;
        }
    }
}

