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

        // GET: api/sessions/published (Manager - all teams)
        [HttpGet("published")]
        public async Task<ActionResult<PagedResponse<SessionResponse>>> GetPublishedForManager(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            var paged = await _sessionService.GetPublishedSessionsForManagerAsync(pageNumber, pageSize);
            return Ok(_mapper.Map<PagedResponse<SessionResponse>>(paged));
        }

        // GET: api/sessions/published/my-team (team của user hiện tại)
        [HttpGet("published/my-team")]
        [Authorize]
        public async Task<ActionResult<PagedResponse<SessionResponse>>> GetPublishedForCurrentTeam(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            try
            {
                var paged = await _sessionService.GetPublishedSessionsForTeamLeaderAsync(
                    memberId.Value,
                    pageNumber,
                    pageSize);
                return Ok(_mapper.Map<PagedResponse<SessionResponse>>(paged));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // GET: api/sessions/1/team-suggestions (Manager only: roleId == 1)
        [HttpGet("{sessionId:long}/team-suggestions")]
        public async Task<ActionResult<IReadOnlyList<SuitableTeamSuggestionResponse>>> GetTeamSuggestions(long sessionId)
        {
            var suggestions = await _sessionService.SuggestSuitableTeamsAsync(sessionId);
            if (suggestions == null)
                return NotFound();

            var response = suggestions.Select(s => _mapper.Map<SuitableTeamSuggestionResponse>(s)).ToList();
            return Ok(response);
        }

        // GET: api/sessions/by-team/{teamId}
        [HttpGet("by-team/{teamId:long}")]
        public async Task<ActionResult<List<SessionResponse>>> GetByTeam(long teamId)
        {
            try
            {
                var sessions = await _sessionService.GetByTeamIdAsync(teamId);
                var response = _mapper.Map<List<SessionResponse>>(sessions);
                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // GET: api/sessions/by-request-and-team
        [HttpGet("by-request-and-team")]
        public async Task<ActionResult<List<SessionResponse>>> GetByRequestAndTeam(
            [FromQuery] long requestId,
            [FromQuery] long teamId)
        {
            try
            {
                var sessions = await _sessionService.GetByRequestAndTeamAsync(requestId, teamId);
                var response = _mapper.Map<List<SessionResponse>>(sessions);
                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // GET: api/sessions/by-request-and-member
        [HttpGet("by-request-and-member")]
        public async Task<ActionResult<List<SessionResponse>>> GetByRequestAndMember(
            [FromQuery] long requestId,
            [FromQuery] long memberId)
        {
            try
            {
                var sessions = await _sessionService.GetByRequestAndMemberAsync(requestId, memberId);
                var response = _mapper.Map<List<SessionResponse>>(sessions);
                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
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

        // GET: api/sessions/1/details
        // Trả Session kèm Assignments -> StaffMember -> User.Email (chỉ lấy Email)
        [HttpGet("{id:long}/details")]
        public async Task<ActionResult<SessionDetailsResponse>> GetDetailsById(long id)
        {
            var item = await _sessionService.GetDetailsByIdAsync(id);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<SessionDetailsResponse>(item));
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

        [HttpPut("cancelled")]
        public async Task<IActionResult> CancelSessions([FromBody] CancelSessionsRequest request)
        {
            if (request == null || request.SessionIds == null || !request.SessionIds.Any())
                return BadRequest("SessionIds không được rỗng");

            var bm = _mapper.Map<CancelSessionsBM>(request);

            await _sessionService.CancelSessionsAsync(bm);

            return NoContent();
        }
        private long? GetMemberIdFromClaims()
        {
            var memberClaim = User.FindFirst("memberId");
            if (memberClaim == null)
                return null;

            return long.TryParse(memberClaim.Value, out var id) ? id : null;
        }
    }
}
