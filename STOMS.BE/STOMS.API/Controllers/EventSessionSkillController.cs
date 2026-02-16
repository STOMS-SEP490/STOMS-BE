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

        // GET: api/event-session-skills/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<EventSessionSkillResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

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
                nameof(GetById),
                new { id = response.EventSessionId },
                response);
        }

        // DELETE: api/event-session-skills/5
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
