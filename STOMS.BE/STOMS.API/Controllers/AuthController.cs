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

            try
            {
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
                    RoleId = result.RoleId,
                    TeamId = result.TeamId
                };

                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                return Unauthorized(ex.Message);
            }
        }

        // POST: api/auth/refresh
        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<ActionResult<AuthTokensResponse>> Refresh(RefreshTokenRequest request)
        {
            if (request == null)
                return BadRequest("Request không hợp lệ");

            try
            {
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
            catch (ArgumentException ex)
            {
                return Unauthorized(ex.Message);
            }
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

            try
            {
                await _authService.LogoutAsync(
                    userId.Value,
                    request.RefreshToken,
                    request.DeviceUid);

                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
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

            try
            {
                await _authService.RequestResetPasswordOtpAsync(email);
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // POST: api/auth/forgot-password/confirm
        [HttpPost("forgot-password/confirm")]
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmResetPassword(ForgotPasswordConfirmRequest request)
        {
            if (request == null)
                return BadRequest("Request không hợp lệ");

            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Otp) ||
                string.IsNullOrWhiteSpace(request.NewPassword) ||
                string.IsNullOrWhiteSpace(request.ConfirmPassword))
            {
                return BadRequest("Email, OTP và mật khẩu mới không được rỗng");
            }

            if (request.NewPassword != request.ConfirmPassword)
                return BadRequest("Mật khẩu mới và nhập lại mật khẩu không khớp");

            try
            {
                await _authService.ResetPasswordWithOtpAsync(
                    request.Email,
                    request.Otp,
                    request.NewPassword);

                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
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
            try
            {
                await _authService.ResetPasswordAsync(
                    request.Email,
                    request.NewPassword,userId.Value);

                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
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

