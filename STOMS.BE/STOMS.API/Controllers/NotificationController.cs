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
    [Route("api/notifications")]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _service;
        private readonly IMapper _mapper;
        private readonly IBackgroundJobService _backgroundJobService;
        public NotificationController(
            INotificationService service,
            IMapper mapper,
            IBackgroundJobService backgroundJobService)
        {
            _service = service;
            _mapper = mapper;
            _backgroundJobService = backgroundJobService;
        }

        // GET: api/notifications/filter
        [HttpGet("filter")]
        [Authorize]
        public async Task<ActionResult<PagedResponse<NotificationResponse>>> GetFilter([FromQuery] NotificationFilterRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized("Token không chứa thông tin member");

            var filter = _mapper.Map<NotificationBM>(request);
            filter.MemberId = memberId.Value;

            if (request.IsRead == true)
                filter.ReadAt = DateTime.MaxValue;
            else if (request.IsRead == false)
                filter.ReadAt = DateTime.MinValue;

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<NotificationResponse>>(paged));
        }

        // GET: api/notifications/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<NotificationResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<NotificationResponse>(item));
        }

        // POST: api/notifications
        [HttpPost]
        [Authorize(Roles = "1")]
        public async Task<IActionResult> Create(NotificationPushRequest request)
        {
            if (request == null)
                return BadRequest("Request không hợp lệ");

            try
            {
                await _service.SendPushToMembersAsync(
                    request.MemberIds ?? Array.Empty<long>(),
                    request.Type,
                    request.Title,
                    request.Message);

                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // POST: api/notifications/session-cannot-be-assigned
        // Team Leader gửi thông báo cho tất cả Manager khi một buổi không thể phân công.
        [HttpPost("session-cannot-be-assigned")]
        [Authorize(Roles = "2")]
        public async Task<IActionResult> NotifyManagersSessionCannotBeAssigned(
            SessionCannotBeAssignedNotifyRequest request)
        {
            if (request == null)
                return BadRequest("Yêu cầu không hợp lệ");
            if (request.SessionId <= 0)
                return BadRequest("Mã buổi không hợp lệ không hợp lệ");
            if (string.IsNullOrWhiteSpace(request.Reason))
                return BadRequest("Lý do không thể phân công không được để trống");

            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized("Token không chứa thông tin member");

            try
            {
                await _service.NotifyManagersSessionCannotBeAssignedAsync(
                    request.SessionId,
                    request.Reason,
                    memberId.Value);

                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/notifications/5
        //[HttpPut("{id:long}")]
        //public async Task<ActionResult<NotificationResponse>> Update(
        //    long id,
        //    NotificationUpdateRequest request)
        //{
        //    var updated = await _service.UpdateAsync(
        //        id,
        //        _mapper.Map<NotificationBM>(request));

        //    if (updated == null)
        //        return NotFound();

        //    return Ok(_mapper.Map<NotificationResponse>(updated));
        //}

        // DELETE: api/notifications/5
        //[HttpDelete("{id:long}")]
        //public async Task<IActionResult> Delete(long id)
        //{
        //    var ok = await _service.DeleteAsync(id);

        //    if (!ok)
        //        return NotFound();

        //    return NoContent();
        //}

        // PUT: api/notifications/{id}/read - member đánh dấu đã đọc
        [HttpPut("{id:long}/read")]
        [Authorize]
        public async Task<ActionResult<NotificationResponse>> MarkAsRead(long id)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            try
            {
                var result = await _service.MarkAsReadAsync(id, memberId.Value);
                return Ok(_mapper.Map<NotificationResponse>(result));
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/notifications/read-all - member đánh dấu đã đọc
        [HttpPut("read-all")]
        [Authorize]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            try
            {
                var updatedCount = await _service.MarkAllAsReadAsync(memberId.Value);

                return Ok(new
                {
                    message = "Đã đánh dấu tất cả thông báo là đã đọc.",
                    updatedCount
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

        [HttpPost("test-notify-today")]
        public async Task<IActionResult> TestNotifyToday()
        {
            await _backgroundJobService.NotifySessionsAndReservationsTodayAsync();
            return Ok("Triggered");
        }
    }
}
