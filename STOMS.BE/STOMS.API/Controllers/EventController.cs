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
    [Route("api/events")]
    public class EventController : ControllerBase
    {
        private readonly IEventService _service;
        private readonly IMapper _mapper;

        public EventController(
            IEventService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/events/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<EventResponse>>> GetFilter([FromQuery] EventFilterRequest request)
        {
            var filter = _mapper.Map<EventBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            var response = _mapper.Map<PagedResponse<EventResponse>>(paged);
            if (response?.Items != null)
                foreach (var item in response.Items)
                {
                    item.EventSessions = null;
                    item.Requests = null;
                }
            return Ok(response);
        }

        // GET: api/events/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<EventResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<EventResponse>(item));
        }

        // POST: api/events
        [HttpPost]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<EventResponse>> Create(EventCreateRequest? request)
        {
            try
            {
                var userId = GetUserIdFromClaims();
                if (userId == null)
                    return Unauthorized();

                var created = await _service.CreateAsync(
                    _mapper.Map<EventBM>(request), userId.Value);

                var response = _mapper.Map<EventResponse>(created);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = response.EventId },
                    response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // PUT: api/events/5/deactivate
        [HttpPut("{id:long}/deactivate")]
        [Authorize(Roles = "1")]

        public async Task<ActionResult<EventResponse>> Deactivate(long id)
        {
            try
            {
                var userId = GetUserIdFromClaims();
                if (userId == null)
                    return Unauthorized();

                if (id <= 0)
                    return BadRequest(new { message = "Id sự kiện không hợp lệ." });

                var updated = await _service.DeactivateAsync(id, userId.Value);

                if (updated == null)
                    return NotFound(new { message = "Không tìm thấy sự kiện" });

                return Ok(_mapper.Map<EventResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
           
        }

        // PUT: api/events/5/activate
        [HttpPut("{id:long}/activate")]
        [Authorize(Roles = "1")]

        public async Task<ActionResult<EventResponse>> Activate(long id)
        {
            try
            {
                var userId = GetUserIdFromClaims();
                if (userId == null)
                    return Unauthorized();

                if (id <= 0)
                    return BadRequest(new { message = "Id sự kiện không hợp lệ." });

                var updated = await _service.ActivateAsync(id, userId.Value);

                if (updated == null)
                    return NotFound(new { message = "Không tìm thấy sự kiện" });

                return Ok(_mapper.Map<EventResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // PUT: api/events/5
        [HttpPut("{id:long}")]
        [Authorize(Roles = "1")]

        public async Task<ActionResult<EventResponse>> Update(
            long id,
            EventUpdateRequest? request)
        {
            try
            {
                var userId = GetUserIdFromClaims();
                if (userId == null)
                    return Unauthorized();

                if (id <= 0)
                    return BadRequest(new { message = "Id sự kiện không hợp lệ." });

                var updated = await _service.UpdateAsync(
                    id,
                    _mapper.Map<EventBM>(request), userId.Value);

                if (updated == null)
                    return NotFound(new { message = "Không tìm thấy sự kiện" });

                return Ok(_mapper.Map<EventResponse>(updated));
            }
            catch (ResourceNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // DELETE: api/events/5
        [HttpDelete("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<IActionResult> Delete(long id)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            var ok = await _service.DeleteAsync(id, userId.Value);

            if (!ok)
                return NotFound();

            return NoContent();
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
