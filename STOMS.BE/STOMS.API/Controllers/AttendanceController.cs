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
    [Route("api/attendances")]
    public class AttendanceController : ControllerBase
    {
        private readonly IAttendanceService _service;
        private readonly IMapper _mapper;
        private readonly IImageStorageService _imageStorage;

        public AttendanceController(
            IAttendanceService service,
            IMapper mapper,
            IImageStorageService imageStorage)
        {
            _service = service;
            _mapper = mapper;
            _imageStorage = imageStorage;
        }

        // GET: api/attendances/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<AttendanceResponse>>> GetFilter([FromQuery] AttendanceFilterRequest request)
        {
            var filter = _mapper.Map<AttendanceBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<AttendanceResponse>>(paged));
        }

        // GET: api/attendances/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<AttendanceResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<AttendanceResponse>(item));
        }

        // POST: api/attendances
        [HttpPost]
        public async Task<ActionResult<AttendanceResponse>> Create(AttendanceCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<AttendanceBM>(request));

            var response = _mapper.Map<AttendanceResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.AttendanceId },
                response);
        }

        // PUT: api/attendances/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<AttendanceResponse>> Update(
            long id,
            AttendanceUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<AttendanceBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<AttendanceResponse>(updated));
        }

        // DELETE: api/attendances/5
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var ok = await _service.DeleteAsync(id);

            if (!ok)
                return NotFound();

            return NoContent();
        }

        // POST: /api/attendances/delegations — chỉ Team Leader (roleId = 2)
        [HttpPost("/api/attendances/delegations")]
        [Authorize]
        public async Task<IActionResult> DelegateAttendance([FromBody] AttendanceDelegateRequest request)
        {
            if (request == null)
                return BadRequest("Request không hợp lệ");

            var roleId = GetRoleIdFromClaims();
            if (roleId != 2)
                return StatusCode(403, "Chỉ Trưởng nhóm mới được uỷ quyền điểm danh.");

            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();


            await _service.DelegateAttendanceAsync(
                request.SessionId,
                request.DelegateToMemberId,
                memberId.Value);

            return NoContent();


        }

        // POST: /api/attendances/checkin
        [HttpPost("/api/attendances/checkin")]
        [Authorize]
        public async Task<ActionResult<AttendanceCheckInBatchResponse>> CheckIn([FromForm] AttendanceCheckInBatchRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            if (request.Image == null || request.Image.Length == 0)
                return BadRequest(new { message = "Vui lòng chọn ảnh xác nhận tham gia." });

            try
            {
                using var checkinStream = request.Image.OpenReadStream();
                var imgCheckinUrl = await _imageStorage.UploadAttendanceImageAsync(
                    request.SessionId,
                    memberId.Value,
                    "checkin",
                    checkinStream,
                    request.Image.FileName,
                    request.Image.ContentType,
                    request.Image.Length);

                var items = request.Items
                    .Select(x => (x.MemberId, x.Note))
                    .ToList();
                var (checkedIn, skippedMemberIds) = await _service.CheckInBatchAsync(
                    request.SessionId,
                    items,
                    memberId.Value,
                    imgCheckinUrl);
                return Ok(new AttendanceCheckInBatchResponse
                {
                    CheckedIn = _mapper.Map<List<AttendanceResponse>>(checkedIn),
                    SkippedMemberIds = skippedMemberIds.ToList()
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
        }

        // POST: /api/attendances/checkout
        [HttpPost("/api/attendances/checkout")]
        [Authorize]
        public async Task<ActionResult<AttendanceCheckOutBatchResponse>> CheckOut([FromForm] AttendanceCheckOutBatchRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            if (request.Image == null || request.Image.Length == 0)
                return BadRequest(new { message = "Vui lòng chọn ảnh xác nhận kết thúc." });

            try
            {
                using var checkoutStream = request.Image.OpenReadStream();
                var imgCheckoutUrl = await _imageStorage.UploadAttendanceImageAsync(
                    request.SessionId,
                    memberId.Value,
                    "checkout",
                    checkoutStream,
                    request.Image.FileName,
                    request.Image.ContentType,
                    request.Image.Length);

                var items = request.Items
                    .Select(x => (x.MemberId, x.Note))
                    .ToList();
                var (checkedOut, notCheckedInMemberIds) = await _service.CheckOutBatchAsync(
                    request.SessionId,
                    items,
                    memberId.Value,
                    imgCheckoutUrl);

                var message = notCheckedInMemberIds.Count > 0
                    ? "Có thành viên chưa check-in nên không thể check-out"
                    : "";

                return Ok(new AttendanceCheckOutBatchResponse
                {
                    CheckedOut = _mapper.Map<List<AttendanceResponse>>(checkedOut),
                    NotCheckedInMemberIds = notCheckedInMemberIds.ToList(),
                    Message = message
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
        }

        private long? GetMemberIdFromClaims()
        {
            var memberClaim = User.FindFirst("memberId");
            if (memberClaim == null)
                return null;

            return long.TryParse(memberClaim.Value, out var id) ? id : null;
        }

        private long? GetRoleIdFromClaims()
        {
            var claim = User.FindFirst("roleId");
            if (claim == null)
                return null;
            return long.TryParse(claim.Value, out var id) ? id : null;
        }
    }
}
