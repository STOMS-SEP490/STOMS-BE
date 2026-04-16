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
        [Authorize]
        public async Task<ActionResult<PagedResponse<TeamSessionResponse>>> GetFilter([FromQuery] TeamSessionFilterRequest request)
        {
            var filter = _mapper.Map<TeamSessionBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<TeamSessionResponse>>(paged));
        }

        // GET: api/team-sessions/{teamId}/{sessionId}
        //[HttpGet("{teamId:long}/{sessionId:long}")]
        //public async Task<ActionResult<TeamSessionResponse>> GetById(long teamId, long sessionId)
        //{
        //    var item = await _service.GetByKeyAsync(teamId, sessionId, includeDetails: true);

        //    if (item == null)
        //        return NotFound();

        //    return Ok(_mapper.Map<TeamSessionResponse>(item));
        //}

        // POST: api/team-sessions
        //[HttpPost]
        //public async Task<ActionResult<TeamSessionResponse>> Create(TeamSessionCreateRequest request)
        //{
        //    var created = await _service.CreateAsync(
        //        _mapper.Map<TeamSessionBM>(request));

        //    var response = _mapper.Map<TeamSessionResponse>(created);

        //    return CreatedAtAction(
        //        nameof(GetById),
        //        new { teamId = response.TeamId, sessionId = response.SessionId },
        //        response);
        //}

        // POST: api/team-sessions/bulk
        [HttpPost("bulk")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<IReadOnlyList<TeamSessionBulkResponse>>> BulkCreate(TeamSessionBulkCreateRequest request)
        {
           

            var itemsBm = request.Items
                .Select(i => new TeamSessionBM
                {
                    TeamId = i.TeamId,
                    SessionId = request.SessionId,
                    TasRequired = i.TasRequired
                })
                .ToList();

            var created = await _service.BulkCreateAsync(request.SessionId, itemsBm);
            var response = created.Select(x => new TeamSessionBulkResponse
            {
                TeamId = x.TeamId,
                SessionId = x.SessionId,
                TasRequired = x.TasRequired
            }).ToList();
            return Ok(response);

        }

        // PUT: api/team-sessions/bulk
        [HttpPut("bulk")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<IReadOnlyList<TeamSessionBulkResponse>>> ReplaceForSession(TeamSessionBulkCreateRequest request)
        {
            if (request.Items == null || request.Items.Count == 0)
                return BadRequest("Danh sách team cho phiên không được để trống.");

            var itemsBm = request.Items
                .Select(i => new TeamSessionBM
                {
                    TeamId = i.TeamId,
                    SessionId = request.SessionId,
                    TasRequired = i.TasRequired
                })
                .ToList();

            try
            {
                var replaced = await _service.ReplaceForSessionAsync(request.SessionId, itemsBm);
                var response = replaced.Select(x => new TeamSessionBulkResponse
                {
                    TeamId = x.TeamId,
                    SessionId = x.SessionId,
                    TasRequired = x.TasRequired
                }).ToList();
                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/team-sessions/{teamId}/{sessionId}
        //[HttpPut("{teamId:long}/{sessionId:long}")]
        //public async Task<ActionResult<TeamSessionResponse>> Update(long teamId, long sessionId, TeamSessionUpdateRequest request)
        //{
        //    var updated = await _service.UpdateAsync(teamId, sessionId, _mapper.Map<TeamSessionBM>(request));

        //    if (updated == null)
        //        return NotFound();

        //    return Ok(_mapper.Map<TeamSessionResponse>(updated));
        //}

        // DELETE: api/team-sessions/{teamId}/{sessionId}
        [HttpDelete("{teamId:long}/{sessionId:long}")]
        public async Task<IActionResult> Delete(long teamId, long sessionId)
        {
            var ok = await _service.DeleteAsync(teamId, sessionId);

            if (!ok)
                return NotFound();

            return NoContent();
        }
    }
}
