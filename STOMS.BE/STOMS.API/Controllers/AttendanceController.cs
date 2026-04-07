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

        public AttendanceController(
            IAttendanceService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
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
                return StatusCode(403, "Chỉ Team Leader (roleId = 2) mới được uỷ quyền điểm danh.");

            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            try
            {
                await _service.DelegateAttendanceAsync(
                    request.SessionId,
                    request.DelegateToMemberId,
                    memberId.Value);

                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // POST: /api/attendance/checkin
        [HttpPost("/api/attendances/checkin")]
        [Authorize]
        public async Task<ActionResult<AttendanceCheckInBatchResponse>> CheckIn(AttendanceCheckInBatchRequest request)
        {
            if (request == null || request.Items == null)
                return BadRequest("Request hoặc danh sách điểm danh không hợp lệ");

            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            try
            {
                var items = request.Items
                    .Select(x => (x.MemberId, x.Note))
                    .ToList();
                var (checkedIn, skippedMemberIds) = await _service.CheckInBatchAsync(
                    request.SessionId,
                    items,
                    memberId.Value);

                return Ok(new AttendanceCheckInBatchResponse
                {
                    CheckedIn = _mapper.Map<List<AttendanceResponse>>(checkedIn),
                    SkippedMemberIds = skippedMemberIds.ToList()
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // POST: /api/attendance/checkout
        [HttpPost("/api/attendances/checkout")]
        [Authorize]
        public async Task<ActionResult<AttendanceCheckOutBatchResponse>> CheckOut(AttendanceCheckOutBatchRequest request)
        {
            if (request == null || request.Items == null || request.Items.Count == 0)
                return BadRequest("Request hoặc danh sách điểm danh không hợp lệ");

            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            try
            {
                var items = request.Items
                    .Select(x => (x.MemberId, x.Note))
                    .ToList();
                var (checkedOut, notCheckedInMemberIds) = await _service.CheckOutBatchAsync(
                    request.SessionId,
                    items,
                    memberId.Value);

                var message = notCheckedInMemberIds.Count > 0
                    ? "Các member sau chưa check-in nên không thể check-out: " + string.Join(", ", notCheckedInMemberIds)
                    : "";

                return Ok(new AttendanceCheckOutBatchResponse
                {
                    CheckedOut = _mapper.Map<List<AttendanceResponse>>(checkedOut),
                    NotCheckedInMemberIds = notCheckedInMemberIds.ToList(),
                    Message = message
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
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
