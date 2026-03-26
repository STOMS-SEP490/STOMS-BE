using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Implementations;
using STOMS.Service.Services.Interfaces;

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
        public async Task<ActionResult<MemberResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<MemberResponse>(item));
        }

        // POST: api/members
        [HttpPost]
        public async Task<ActionResult<MemberResponse>> Create(MemberCreateRequest request)
        {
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

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            MemberBM? updated = null;
            try
            {
                updated = await _service.UpdateAsync(
                    tokenMemberId.Value,
                    _mapper.Map<MemberBM>(request));
            }
            catch (ArgumentException ex) when (avatarFile != null && ex.Message.Contains("Không có thay đổi"))
            {
                // Nếu chỉ upload avatar mà các field text không thay đổi, MemberService sẽ ném "NO CHANGE".
                // Trường hợp này vẫn cho phép upload avatar (vì controller xử lý avatarFile sau).
                updated = await _service.GetByIdAsync(tokenMemberId.Value, includeDetails: true);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }

            if (updated == null)
                return NotFound();

            if (avatarFile != null)
            {
                try
                {
                    await using var stream = avatarFile.OpenReadStream();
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

        // PUT: api/members/5/avatar — upload ảnh avatar lên Cloudinary và cập nhật AvatarUrl
        [HttpPut("{id:long}/avatar")]
        [RequestSizeLimit(MaxAvatarSizeBytes)]
        public async Task<ActionResult<MemberResponse>> UploadAvatar(long id, IFormFile file)
        {
            if (file == null)
                return BadRequest("Vui lòng chọn file ảnh.");

            try
            {
                await using var stream = file.OpenReadStream();
                var updated = await _service.UploadAvatarAsync(id, stream, file.FileName, file.ContentType ?? "", file.Length);
                if (updated == null)
                    return NotFound();
                return Ok(_mapper.Map<MemberResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // DELETE: api/members/5
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var ok = await _service.DeleteAsync(id);

            if (!ok)
                return NotFound();

            return NoContent();
        }


        [HttpGet("{memberId:long}/teaching-schedule")]
        public async Task<ActionResult<PagedResponse<MemberTeachingScheduleResponse>>>GetMemberTeachingSchedule(
            [FromRoute] long memberId,
            [FromQuery] MemberTeachingScheduleRequest request)
        {
            var bm = _mapper.Map<MemberTeachingScheduleBM>(request);

            var result = await _service.GetMemberTeachingScheduleAsync(memberId, bm);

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
    }
}
