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
    [Route("api/event-sessions")]
    public class EventSessionController : ControllerBase
    {
        private readonly IEventSessionService _service;
        private readonly IMapper _mapper;

        public EventSessionController(
            IEventSessionService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/event-sessions/filter
        [HttpGet("filter")]
        [Authorize]

        public async Task<ActionResult<PagedResponse<EventSessionResponse>>> GetFilter([FromQuery] EventSessionFilterRequest request)
        {
            var filter = _mapper.Map<EventSessionBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<EventSessionResponse>>(paged));
        }

        // GET: api/event-sessions/1
        [HttpGet("{id:long}")]
        [Authorize]

        public async Task<ActionResult<EventSessionResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<EventSessionResponse>(item));
        }

        // POST: api/event-sessions
        [HttpPost]
        [Authorize(Roles = "1")]

        public async Task<ActionResult<EventSessionResponse>> Create(EventSessionCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<EventSessionBM>(request));

            var response = _mapper.Map<EventSessionResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.EventSessionId },
                response);
        }

        // PUT: api/event-sessions/5
        [HttpPut("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<EventSessionResponse>> Update(
            long id,
            EventSessionUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<EventSessionBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<EventSessionResponse>(updated));
        }

        // DELETE: api/event-sessions/5
        [HttpDelete("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<IActionResult> Delete(long id)
        {
            var ok = await _service.DeleteAsync(id);

            if (!ok)
                return NotFound();

            return NoContent();
        }
    }
}
