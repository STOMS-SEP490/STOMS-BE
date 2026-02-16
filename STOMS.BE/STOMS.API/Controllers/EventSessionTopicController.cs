using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/event-session-topics")]
    public class EventSessionTopicController : ControllerBase
    {
        private readonly IEventSessionTopicService _service;
        private readonly IMapper _mapper;

        public EventSessionTopicController(
            IEventSessionTopicService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/event-session-topics/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<EventSessionTopicResponse>>> GetFilter([FromQuery] EventSessionTopicFilterRequest request)
        {
            var filter = _mapper.Map<EventSessionTopicBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<EventSessionTopicResponse>>(paged));
        }

        // GET: api/event-session-topics/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<EventSessionTopicResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<EventSessionTopicResponse>(item));
        }

        // POST: api/event-session-topics
        [HttpPost]
        public async Task<ActionResult<EventSessionTopicResponse>> Create(EventSessionTopicCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<EventSessionTopicBM>(request));

            var response = _mapper.Map<EventSessionTopicResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.EventSessionId },
                response);
        }

        // DELETE: api/event-session-topics/5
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
