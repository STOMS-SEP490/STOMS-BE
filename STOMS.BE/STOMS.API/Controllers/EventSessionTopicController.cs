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

        // POST: api/event-session-topics/event-session/{eventSessionId}/topics/bulk — gán nhiều topic cho 1 buổi
        [HttpPost("event-session/{eventSessionId:long}/topics/bulk")]
        public async Task<IActionResult> AssignMany(long eventSessionId, [FromBody] EventSessionTopicBulkRequest request)
        {
            var topicIds = request?.TopicIds ?? new List<long>();
            if (topicIds.Count == 0)
                return BadRequest(new { message = "topicIds không được rỗng" });

            await _service.AssignManyAsync(eventSessionId, topicIds);
            return NoContent();
        }

        // PUT: api/event-session-topics/event-session/{eventSessionId}/topics/activate — bật nhiều topic
        [HttpPut("event-session/{eventSessionId:long}/topics/activate")]
        public async Task<IActionResult> ActivateMany(long eventSessionId, [FromBody] EventSessionTopicBulkRequest request)
        {
            var topicIds = request?.TopicIds ?? new List<long>();
            if (topicIds.Count == 0)
                return BadRequest(new { message = "topicIds không được rỗng" });

            await _service.ActivateManyAsync(eventSessionId, topicIds);
            return NoContent();
        }

        // PUT: api/event-session-topics/event-session/{eventSessionId}/topics/deactivate — tắt nhiều topic
        [HttpPut("event-session/{eventSessionId:long}/topics/deactivate")]
        public async Task<IActionResult> DeactivateMany(long eventSessionId, [FromBody] EventSessionTopicBulkRequest request)
        {
            var topicIds = request?.TopicIds ?? new List<long>();
            if (topicIds.Count == 0)
                return BadRequest(new { message = "topicIds không được rỗng" });

            await _service.DeactivateManyAsync(eventSessionId, topicIds);
            return NoContent();
        }

        // PATCH: api/event-session-topics/event-session/{eventSessionId}/topic/{topicId}/reactivate - set IsActive = true
        [HttpPatch("event-session/{eventSessionId:long}/topic/{topicId:long}/reactivate")]
        public async Task<ActionResult<EventSessionTopicResponse>> Reactivate(long eventSessionId, long topicId)
        {
            var reactivated = await _service.ReactivateByCompositeKeyAsync(eventSessionId, topicId);

            if (reactivated == null)
                return NotFound();

            return Ok(_mapper.Map<EventSessionTopicResponse>(reactivated));
        }

        // DELETE: api/event-session-topics/{eventSessionId}?topicId={topicId} - soft delete (IsActive = false)
        [HttpDelete("{eventSessionId:long}")]
        public async Task<IActionResult> Delete(long eventSessionId, [FromQuery] long topicId)
        {
            var ok = await _service.DeleteByCompositeKeyAsync(eventSessionId, topicId);

            if (!ok)
                return NotFound();

            return NoContent();
        }
    }
}
