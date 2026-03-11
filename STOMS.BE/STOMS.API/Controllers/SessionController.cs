using System.Linq;
using System.Threading.Tasks;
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
    [Route("api/sessions")]
    public class SessionController : ControllerBase
    {
        private readonly ISessionService _sessionService;
        private readonly IMapper _mapper;

        public SessionController(
            ISessionService sessionService,
            IMapper mapper)
        {
            _sessionService = sessionService;
            _mapper = mapper;
        }

        // GET: api/sessions/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<SessionResponse>>> GetFilter([FromQuery] SessionFilterRequest request)
        {
            var filter = _mapper.Map<SessionBM>(request);

            var paged = await _sessionService.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<SessionResponse>>(paged));
        }

        // GET: api/sessions/1/team-suggestions (Manager only: roleId == 1)
        [HttpGet("{sessionId:long}/team-suggestions")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<IReadOnlyList<SuitableTeamSuggestionResponse>>> GetTeamSuggestions(long sessionId)
        {
            var suggestions = await _sessionService.SuggestSuitableTeamsAsync(sessionId);
            if (suggestions == null)
                return NotFound();

            var response = suggestions.Select(s => _mapper.Map<SuitableTeamSuggestionResponse>(s)).ToList();
            return Ok(response);
        }

        // GET: api/sessions/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<SessionResponse>> GetById(long id)
        {
            var item = await _sessionService.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<SessionResponse>(item));
        }

        // POST: api/sessions
        [HttpPost]
        public async Task<ActionResult<SessionResponse>> Create(SessionCreateRequest request)
        {
            var created = await _sessionService.CreateAsync(
                _mapper.Map<SessionBM>(request));

            var response = _mapper.Map<SessionResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.SessionId },
                response);
        }

        // PUT: api/sessions/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<SessionResponse>> Update(
            long id,
            SessionUpdateRequest request)
        {
            var updated = await _sessionService.UpdateAsync(
                id,
                _mapper.Map<SessionBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<SessionResponse>(updated));
        }

        // DELETE: api/sessions/5
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var ok = await _sessionService.DeleteAsync(id);

            if (!ok)
                return NotFound();

            return NoContent();
        }
    }
}
