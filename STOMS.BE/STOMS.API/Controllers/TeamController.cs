using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Implementations;
using STOMS.Service.Services.Interfaces;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/teams")]
    public class TeamController : ControllerBase
    {
        private readonly ITeamService _service;
        private readonly IMapper _mapper;

        public TeamController(
            ITeamService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/teams/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<TeamResponse>>> GetFilter([FromQuery] TeamFilterRequest request)
        {
            var filter = _mapper.Map<TeamBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<TeamResponse>>(paged));
        }

        // GET: api/teams/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<TeamResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<TeamResponse>(item));
        }

        // POST: api/teams
        [HttpPost]
        public async Task<ActionResult<TeamResponse>> Create(TeamCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<TeamBM>(request));

            var response = _mapper.Map<TeamResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.TeamId },
                response);
        }

        // PUT: api/teams/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<TeamResponse>> Update(
            long id,
            TeamUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<TeamBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<TeamResponse>(updated));
        }

        // PUT: api/teams/5/leader
        [HttpPut("{id:long}/leader")]
        public async Task<ActionResult<TeamResponse>> AssignLeader(
            long id,
            TeamLeaderAssignRequest request)
        {
            try
            {
                var updated = await _service.AssignLeaderAsync(id, request.LeaderMemberId);
                if (updated == null)
                    return NotFound();

                return Ok(_mapper.Map<TeamResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // POST: api/team-members
        [HttpPost("/api/team-members")]
        public async Task<IActionResult> AddMembers([FromBody] TeamMemberAddRequest request)
        {
            if (request?.MemberIds == null || request.MemberIds.Count == 0)
                return BadRequest(new { message = "Danh sách MemberIds là bắt buộc và không được để trống." });

            try
            {
                await _service.AddMembersAsync(request.TeamId, request.MemberIds);
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // DELETE: api/team-members
        [HttpDelete("/api/team-members")]
        public async Task<IActionResult> RemoveMembers([FromBody] TeamMemberRemoveRequest request)
        {
            if (request?.MemberIds == null || request.MemberIds.Count == 0)
                return BadRequest(new { message = "Danh sách MemberIds là bắt buộc và không được để trống." });

            try
            {
                await _service.RemoveMembersAsync(request.MemberIds);
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // DELETE: api/teams/5
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var ok = await _service.DeleteAsync(id);

            if (!ok)
                return NotFound();

            return NoContent();
        }

        [HttpGet("member/{memberId:long}")]
        public async Task<IActionResult> GetTeamByMemberId([FromRoute]long memberId)
        {

            var result = await _service.GetTeamByMemberIdAsync(memberId);

            return Ok(_mapper.Map<TeamDetailResponse>(result));
        }
    }
}
