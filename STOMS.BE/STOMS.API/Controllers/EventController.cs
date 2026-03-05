using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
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
        public async Task<ActionResult<EventResponse>> Create(EventCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<EventBM>(request));

            var response = _mapper.Map<EventResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.EventId },
                response);
        }

        // PUT: api/events/5/deactivate
        [HttpPut("{id:long}/deactivate")]
        public async Task<ActionResult<EventResponse>> Deactivate(long id)
        {
            try
            {
                var updated = await _service.DeactivateAsync(id);

                if (updated == null)
                    return NotFound();

                return Ok(_mapper.Map<EventResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/events/5/activate
        [HttpPut("{id:long}/activate")]
        public async Task<ActionResult<EventResponse>> Activate(long id)
        {
            var updated = await _service.ActivateAsync(id);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<EventResponse>(updated));
        }

        // PUT: api/events/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<EventResponse>> Update(
            long id,
            EventUpdateRequest request)
        {
            try
            {
                var updated = await _service.UpdateAsync(
                    id,
                    _mapper.Map<EventBM>(request));

                if (updated == null)
                    return NotFound();

                return Ok(_mapper.Map<EventResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // DELETE: api/events/5
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var ok = await _service.DeleteAsync(id);

            if (!ok)
                return NotFound();

            return NoContent();
        }
    }
}
