using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/team-sessions")]
    public class TeamSessionController : ControllerBase
    {
        private readonly ITeamSessionService _service;
        private readonly IMapper _mapper;

        public TeamSessionController(
            ITeamSessionService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/team-sessions/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<TeamSessionResponse>>> GetFilter([FromQuery] TeamSessionFilterRequest request)
        {
            var filter = _mapper.Map<TeamSessionBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<TeamSessionResponse>>(paged));
        }

        // GET: api/team-sessions/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<TeamSessionResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<TeamSessionResponse>(item));
        }

        // POST: api/team-sessions
        [HttpPost]
        public async Task<ActionResult<TeamSessionResponse>> Create(TeamSessionCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<TeamSessionBM>(request));

            var response = _mapper.Map<TeamSessionResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.TeamSessionId },
                response);
        }

        // PUT: api/team-sessions/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<TeamSessionResponse>> Update(long id, TeamSessionUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(id, _mapper.Map<TeamSessionBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<TeamSessionResponse>(updated));
        }

        // DELETE: api/team-sessions/5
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
