using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/event-session-skills")]
    public class EventSessionSkillController : ControllerBase
    {
        private readonly IEventSessionSkillService _service;
        private readonly IMapper _mapper;

        public EventSessionSkillController(
            IEventSessionSkillService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/event-session-skills/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<EventSessionSkillResponse>>> GetFilter([FromQuery] EventSessionSkillFilterRequest request)
        {
            var filter = _mapper.Map<EventSessionSkillBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<EventSessionSkillResponse>>(paged));
        }

        // GET: api/event-session-skills/event-session/{eventSessionId}/skill/{skillId}
        [HttpGet("event-session/{eventSessionId:long}/skill/{skillId:long}")]
        public async Task<ActionResult<EventSessionSkillResponse>> GetByCompositeKey(long eventSessionId, long skillId)
        {
            var item = await _service.GetByCompositeKeyAsync(eventSessionId, skillId);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<EventSessionSkillResponse>(item));
        }

        // POST: api/event-session-skills
        [HttpPost]
        public async Task<ActionResult<EventSessionSkillResponse>> Create(EventSessionSkillCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<EventSessionSkillBM>(request));

            var response = _mapper.Map<EventSessionSkillResponse>(created);

            return CreatedAtAction(
                nameof(GetByCompositeKey),
                new { eventSessionId = response.EventSessionId, skillId = response.SkillId },
                response);
        }

        // PATCH: api/event-session-skills/event-session/{eventSessionId}/skill/{skillId}/reactivate - set IsActive = true
        [HttpPatch("event-session/{eventSessionId:long}/skill/{skillId:long}/reactivate")]
        public async Task<ActionResult<EventSessionSkillResponse>> Reactivate(long eventSessionId, long skillId)
        {
            var reactivated = await _service.ReactivateByCompositeKeyAsync(eventSessionId, skillId);

            if (reactivated == null)
                return NotFound();

            return Ok(_mapper.Map<EventSessionSkillResponse>(reactivated));
        }

        // DELETE: api/event-session-skills/{eventSessionId}?skillId={skillId} - soft delete (IsActive = false)
        [HttpDelete("{eventSessionId:long}")]
        public async Task<IActionResult> Delete(long eventSessionId, [FromQuery] long skillId)
        {
            var ok = await _service.DeleteByCompositeKeyAsync(eventSessionId, skillId);

            if (!ok)
                return NotFound();

            return NoContent();
        }
    }
}
