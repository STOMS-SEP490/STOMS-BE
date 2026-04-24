using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.Common;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Interfaces;
using System.IO;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/members")]
    public class MemberController : ControllerBase
    {
        private static readonly EmailAddressAttribute EmailValidator = new EmailAddressAttribute();

        private readonly IMemberService _service;
        private readonly IMapper _mapper;
        private readonly IFaceRecognitionService _faceRecognition;

        private const long MaxAvatarSizeBytes = 5 * 1024 * 1024; // 5 MB (phải trùng với giới hạn trong service)

        public MemberController(IMemberService service, IMapper mapper, IFaceRecognitionService faceRecognition)
        {
            _service = service;
            _mapper = mapper;
            _faceRecognition = faceRecognition;
        }

        // GET: api/members/filter
        [HttpGet("filter")]
        [Authorize]
        public async Task<ActionResult<PagedResponse<MemberResponse>>> GetFilter([FromQuery] MemberFilterRequest request)
        {
            var filter = _mapper.Map<MemberBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<MemberResponse>>(paged));
        }

        // GET: api/members/1
        [HttpGet("{id:long}")]
        [Authorize]

        public async Task<ActionResult<MemberResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<MemberResponse>(item));
        }

        // POST: api/members
        [HttpPost]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<MemberResponse>> Create(MemberCreateRequest request)
        {
            if (request == null)
                return BadRequest("Request không hợp lệ");

            request.Email = (request.Email ?? "").Trim();
            request.FullName = (request.FullName ?? "").Trim();

            if (string.IsNullOrWhiteSpace(request.Email))
                return BadRequest("Email không được để trống");

            if (!EmailValidator.IsValid(request.Email))
                return BadRequest("Email không đúng định dạng");

            if (string.IsNullOrWhiteSpace(request.FullName))
                return BadRequest("Họ tên không được để trống");

            var allowedRoleIds = new HashSet<long> { (long)StaffRole.Teacher, (long)StaffRole.Ta };
            if (!allowedRoleIds.Contains(request.RoleId))
                return BadRequest("Vai trò chỉ được phép là Giảng viên hoặc Sinh viên.");

            var created = await _service.CreateAsync(
                _mapper.Map<MemberBM>(request));

            var response = _mapper.Map<MemberResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.MemberId },
                response);
        }

        // PUT: api/members/5
        [Authorize]
        [HttpPut]
        [RequestSizeLimit(MaxAvatarSizeBytes)]
        public async Task<ActionResult<MemberResponse>> Update(
            [FromForm] MemberUpdateRequest request,
            IFormFile? avatarFile)
        {
            var tokenMemberId = GetMemberIdFromClaims();
            if (tokenMemberId == null)
                return Unauthorized("Token không chứa thông tin member");

            if (request == null)
                return BadRequest("Request không hợp lệ");

            // Chỉ validate phần multipart / HTTP ở đây; quy tắc hồ sơ + trùng SĐT/CCCD xử lý trong MemberService.
            byte[]? avatarBytes = null;
            if (avatarFile != null)
            {
                if (avatarFile.Length <= 0)
                    return BadRequest("File avatar không hợp lệ");
                if (avatarFile.Length > MaxAvatarSizeBytes)
                    return BadRequest("Kích thước avatar không được vượt quá 5MB");

                var contentType = avatarFile.ContentType ?? "";
                if (!contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                    return BadRequest("Avatar phải là file ảnh");

                var ext = Path.GetExtension(avatarFile.FileName);
                var allowedExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    ".jpg", ".jpeg", ".png", ".webp"
                };
                if (!string.IsNullOrWhiteSpace(ext) && !allowedExts.Contains(ext))
                    return BadRequest("Định dạng ảnh không được hỗ trợ (chỉ chấp nhận .jpg, .jpeg, .png, .webp)");

                // Đọc bytes 1 lần — dùng cho cả validate và upload
                using (var ms = new MemoryStream())
                {
                    await avatarFile.OpenReadStream().CopyToAsync(ms);
                    avatarBytes = ms.ToArray();
                }

                // Validate khuôn mặt: đúng 1 mặt, rõ ràng, không bị che
                var faceError = await _faceRecognition.ValidateAvatarFaceAsync(avatarBytes);
                if (faceError != null)
                    return BadRequest(new { message = faceError });
            }

            var bm = _mapper.Map<MemberBM>(request);
            var hasAvatarChanges = avatarFile != null && avatarFile.Length > 0;
            var updated = await _service.UpdateAsync(tokenMemberId.Value, bm);

            if (hasAvatarChanges)
            {
                // Dùng lại bytes đã đọc khi validate (tránh đọc stream 2 lần)
                var uploadStream = new MemoryStream(avatarBytes!);
                updated = await _service.UploadAvatarAsync(
                    tokenMemberId.Value, uploadStream, avatarFile!.FileName,
                    avatarFile.ContentType ?? "", avatarFile.Length);
            }

            return Ok(_mapper.Map<MemberResponse>(updated));
        }

        // PUT: api/members/5 — Manager cập nhật hồ sơ member theo id
        [HttpPut("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<MemberResponse>> UpdateByManager(
            long id,
            [FromBody] MemberManagerUpdateRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized("Token không chứa thông tin user");

            if (request == null)
                return BadRequest("Request không hợp lệ");

            if (id <= 0)
                return BadRequest("Mã thành viên không hợp lệ");

            // Validate cơ bản (service sẽ validate chi tiết + check trùng)
            request.FullName = (request.FullName ?? "").Trim();
            request.Phone = (request.Phone ?? "").Trim();
            request.Cin = (request.Cin ?? "").Trim();
            request.Address = request.Address?.Trim();
            request.BankCode = request.BankCode?.Trim();
            request.BankName = request.BankName?.Trim();
            request.TaxNumber = request.TaxNumber?.Trim();

            if (string.IsNullOrWhiteSpace(request.FullName))
                return BadRequest("Họ tên không được để trống");
            if (string.IsNullOrWhiteSpace(request.Phone))
                return BadRequest("Số điện thoại không được để trống");
            if (string.IsNullOrWhiteSpace(request.Cin))
                return BadRequest("CCCD không được để trống");

            if (!string.IsNullOrEmpty(request.TaxNumber) && request.TaxNumber.Length > 30)
                return BadRequest("Mã số thuế tối đa 30 ký tự");

            var bm = _mapper.Map<MemberBM>(request);
            var updated = await _service.UpdateByManagerAsync(id, bm, userId.Value);
            return Ok(_mapper.Map<MemberResponse>(updated));
        }

        // DELETE: api/members/5
        //[HttpDelete("{id:long}")]
        //public async Task<IActionResult> Delete(long id)
        //{
        //    var ok = await _service.DeleteAsync(id);

        //    if (!ok)
        //        return NotFound();

        //    return NoContent();
        //}


        [HttpGet("teaching-schedule")]
        [Authorize]
        public async Task<ActionResult<PagedResponse<MemberTeachingScheduleResponse>>>GetMemberTeachingSchedule(
            [FromQuery] MemberTeachingScheduleRequest request)
        {
            var tokenMemberId = GetMemberIdFromClaims();
            if (tokenMemberId == null)
                return Unauthorized("Token không chứa thông tin member");

            var member = await _service.GetByIdAsync(tokenMemberId.Value, includeDetails: false);
            if (member == null)
                return NotFound("Không tìm thấy thành viên");

            var bm = _mapper.Map<MemberTeachingScheduleBM>(request);

            var result = await _service.GetMemberTeachingScheduleAsync(tokenMemberId.Value, bm);

            var response = _mapper.Map<PagedResponse<MemberTeachingScheduleResponse>>(result);

            return Ok(response);
        }

        // PUT: api/members/{memberId}/role
        // Manager assign role (Teacher/TA) for a member
        [HttpPut("{memberId:long}/role")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<MemberResponse>> AssignMemberRole(
            long memberId,
            [FromBody] MemberAssignRoleRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized("Token không chứa thông tin user");

            if (request == null)
                return BadRequest("Request không hợp lệ");

            if (memberId <= 0)
                return BadRequest("Mã thành viên không hợp lệ");

            if (request.RoleId <= 0)
                return BadRequest("Mã vai trò không hợp lệ");

            var allowedRoleIds = new HashSet<long>
            {
                (long)StaffRole.Teacher,
                (long)StaffRole.Ta
            };

            if (!allowedRoleIds.Contains(request.RoleId))
                return BadRequest("Vai trò chỉ được phép là Teacher hoặc TA");

            var updated = await _service.AssignMemberRoleAsync(memberId, request.RoleId, userId.Value);

            return Ok(_mapper.Map<MemberResponse>(updated));
        }

        private long? GetMemberIdFromClaims()
        {
            var memberClaim = User.FindFirst("memberId");
            if (memberClaim == null)
                return null;
            return long.TryParse(memberClaim.Value, out var id) ? id : null;
        }

        private long? GetUserIdFromClaims()
        {
            var userClaim = User.FindFirst("userId");
            if (userClaim == null)
                return null;
            return long.TryParse(userClaim.Value, out var id) ? id : null;
        }
    }
}
