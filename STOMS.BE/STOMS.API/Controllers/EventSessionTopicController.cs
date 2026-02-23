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

        // GET: api/event-session-topics/event-session/{eventSessionId}/topic/{topicId}
        [HttpGet("event-session/{eventSessionId:long}/topic/{topicId:long}")]
        public async Task<ActionResult<EventSessionTopicResponse>> GetByCompositeKey(long eventSessionId, long topicId)
        {
            var item = await _service.GetByCompositeKeyAsync(eventSessionId, topicId);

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
                nameof(GetByCompositeKey),
                new { eventSessionId = response.EventSessionId, topicId = response.TopicId },
                response);
        }

        // DELETE: api/event-session-topics/{id}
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
