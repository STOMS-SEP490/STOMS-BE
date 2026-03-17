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
    [Route("api/users")]
    public class UserController : ControllerBase
    {
        private readonly IUserService _service;
        private readonly IMapper _mapper;

        public UserController(
            IUserService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/users/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<UserResponse>>> GetFilter([FromQuery] UserFilterRequest request)
        {
            var filter = _mapper.Map<UserBM>(request);
            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize); 

            return Ok(_mapper.Map<PagedResponse<UserResponse>>(paged));
        }

        // GET: api/users/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<UserResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<UserResponse>(item));
        }

        // POST: api/users
        [HttpPost]
        public async Task<ActionResult<UserResponse>> Create(UserCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<UserBM>(request));

            var response = _mapper.Map<UserResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.UserId },
                response);
        }

        // POST: api/users/bulk — tạo hàng loạt user (mật khẩu mặc định stoms123). Mỗi phần tử có thể kèm thông tin member để tạo member tương ứng.
        [HttpPost("bulk")]
        public async Task<ActionResult<IReadOnlyList<UserResponse>>> CreateBulk(UserBulkCreateRequest request)
        {
            if (request == null)
                return BadRequest("Request không hợp lệ");
            if (request.Users == null || request.Users.Count == 0)
                return BadRequest("Users không được rỗng");

            try
            {
                var items = request.Users.Select(_mapper.Map<UserBulkItemBM>).ToList();
                var created = await _service.CreateBulkAsync(request.RoleId, items);
                var response = created.Select(_mapper.Map<UserResponse>).ToList();
                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/users/5 — chỉ cập nhật Email, RoleId, IsActive
        [HttpPut("{id:long}")]
        public async Task<ActionResult<UserResponse>> Update(
            long id,
            UserUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<UserBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<UserResponse>(updated));
        }

        [Authorize]
        [HttpPut("{id:long}/change-password")]
        public async Task<ActionResult<UserResponse>> ChangePassword(
            long id,
            UserChangePasswordRequest request)
        {
            var tokenUserId = GetUserIdFromClaims();
            var tokenRoleId = GetRoleIdFromClaims();

            if (tokenUserId == null)
                return Unauthorized("Token không hợp lệ");

            bool isSelf = tokenUserId.Value == id;
            bool isManager = tokenRoleId == 1;

            if (!isSelf && !isManager)
                return StatusCode(403, "Bạn không có quyền đổi mật khẩu cho người dùng này");

            if (request == null || string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest("Mật khẩu mới không được rỗng");

            try
            {
                var updated = await _service.ChangePasswordAsync(id, request.NewPassword);
                if (updated == null)
                    return NotFound();
                return Ok(_mapper.Map<UserResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/users/5/activate — đặt IsActive = true
        [HttpPut("{id:long}/activate")]
        public async Task<ActionResult<UserResponse>> Activate(long id)
        {
            var updated = await _service.SetActiveAsync(id, isActive: true);
            if (updated == null)
                return NotFound();
            return Ok(_mapper.Map<UserResponse>(updated));
        }

        // PUT: api/users/5/deactivate — đặt IsActive = false
        [HttpPut("{id:long}/deactivate")]
        public async Task<ActionResult<UserResponse>> Deactivate(long id)
        {
            var updated = await _service.SetActiveAsync(id, isActive: false);
            if (updated == null)
                return NotFound();
            return Ok(_mapper.Map<UserResponse>(updated));
        }

        // PUT: api/users/assign-role — gán 1 role cho 1 hoặc nhiều user. Body: RoleId, UserIds.
        [HttpPut("assign-role")]
        public async Task<ActionResult<IReadOnlyList<UserResponse>>> AssignRole(UserAssignRoleRequest request)
        {
            if (request == null || request.UserIds == null || request.UserIds.Count == 0)
                return BadRequest("UserIds không được rỗng");

            try
            {
                var updated = await _service.AssignRoleAsync(request.RoleId, request.UserIds);
                var response = updated.Select(_mapper.Map<UserResponse>).ToList();
                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // DELETE: api/users/5
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var ok = await _service.DeleteAsync(id);

            if (!ok)
                return NotFound();

            return NoContent();
        }

        private long? GetUserIdFromClaims()
        {
            var claim = User.FindFirst("userId");
            if (claim == null) return null;
            return long.TryParse(claim.Value, out var id) ? id : null;
        }

        private long? GetRoleIdFromClaims()
        {
            var claim = User.FindFirst("roleId");
            if (claim == null) return null;
            return long.TryParse(claim.Value, out var id) ? id : null;
        }
    }
}
