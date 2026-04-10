using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Interfaces;
using System.IO;
using System.Text.RegularExpressions;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/members")]
    public class MemberController : ControllerBase
    {
        private readonly IMemberService _service;
        private readonly IMapper _mapper;

        private const long MaxAvatarSizeBytes = 5 * 1024 * 1024; // 5 MB (phải trùng với giới hạn trong service)

        public MemberController(IMemberService service, IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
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
        //[HttpPost]
        //public async Task<ActionResult<MemberResponse>> Create(MemberCreateRequest request)
        //{
        //    var created = await _service.CreateAsync(
        //        _mapper.Map<MemberBM>(request));

        //    var response = _mapper.Map<MemberResponse>(created);

        //    return CreatedAtAction(
        //        nameof(GetById),
        //        new { id = response.MemberId },
        //        response);
        //}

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
            }

            var bm = _mapper.Map<MemberBM>(request);
            NormalizeMemberProfileForUpdate(bm);
            var validationError = ValidateMemberProfileForUpdate(bm);
            if (validationError != null)
                return BadRequest(validationError);

            var memberExists = await _service.GetByIdAsync(tokenMemberId.Value, includeDetails: false);
            if (memberExists == null)
                return NotFound("Không tìm thấy người dùng");

            if (await _service.IsPhoneDuplicateAsync(tokenMemberId.Value, bm.Phone))
                return Conflict("Số điện thoại đã tồn tại");

            if (await _service.IsCinDuplicateAsync(tokenMemberId.Value, bm.Cin))
                return Conflict("CCCD đã tồn tại");

            var hasAvatarChanges = avatarFile != null && avatarFile.Length > 0;
            var updated = await _service.UpdateAsync(
                tokenMemberId.Value,
                bm,
                hasAvatarChanges);

            if (updated == null)
                return NotFound("Không tìm thấy người dùng");

            if (hasAvatarChanges)
            {
                try
                {
                    await using var stream = avatarFile!.OpenReadStream();
                    updated = await _service.UploadAvatarAsync(
                        tokenMemberId.Value, stream, avatarFile.FileName,
                        avatarFile.ContentType ?? "", avatarFile.Length);

                    if (updated == null)
                        return NotFound();
                }
                catch (ArgumentException ex)
                {
                    return BadRequest(ex.Message);
                }
            }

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
        private long? GetMemberIdFromClaims()
        {
            var memberClaim = User.FindFirst("memberId");
            if (memberClaim == null)
                return null;
            return long.TryParse(memberClaim.Value, out var id) ? id : null;
        }

        private static void NormalizeMemberProfileForUpdate(MemberBM m)
        {
            m.FullName = (m.FullName ?? "").Trim();
            m.Phone = (m.Phone ?? "").Trim();
            m.Address = m.Address?.Trim();
            m.Cin = (m.Cin ?? "").Trim();
            m.BankCode = m.BankCode?.Trim();
            m.BankName = m.BankName?.Trim();
            m.TaxNumber = m.TaxNumber?.Trim();
        }

        private static string? ValidateMemberProfileForUpdate(MemberBM m)
        {
            if (string.IsNullOrWhiteSpace(m.FullName))
                return "Họ tên không được để trống";

            if (string.IsNullOrWhiteSpace(m.Phone))
                return "Số điện thoại không được để trống";

            if (string.IsNullOrWhiteSpace(m.Cin))
                return "CCCD không được để trống";

            if (m.FullName.Length > 120)
                return "Họ tên tối đa 120 ký tự";

            if (m.Phone.Length != 10)
                return "Số điện thoại phải gồm đúng 10 chữ số";

            if (!string.IsNullOrEmpty(m.Address) && m.Address.Length > 255)
                return "Địa chỉ tối đa 255 ký tự";

            if (m.Cin.Length != 12)
                return "CCCD phải gồm đúng 12 chữ số";

            if (!string.IsNullOrEmpty(m.BankCode) && m.BankCode.Length > 30)
                return "Mã ngân hàng tối đa 30 ký tự";

            if (!string.IsNullOrEmpty(m.BankName) && m.BankName.Length > 30)
                return "Tên ngân hàng tối đa 30 ký tự";

            if (!string.IsNullOrEmpty(m.TaxNumber) && m.TaxNumber.Length > 30)
                return "Mã số thuế tối đa 30 ký tự";

            if (!Regex.IsMatch(m.Phone, @"^\d{10}$"))
                return "Số điện thoại phải gồm đúng 10 chữ số";

            if (!Regex.IsMatch(m.Cin, @"^\d{12}$"))
                return "CCCD phải gồm đúng 12 chữ số";

            return null;
        }
    }
}
