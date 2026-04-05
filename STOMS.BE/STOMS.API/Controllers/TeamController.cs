using AutoMapper;
using Microsoft.AspNetCore.Authorization;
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
        private readonly IMemberService _memberService;
        public TeamController(
            ITeamService service,
            IMapper mapper,
            IMemberService memberService)
        {
            _service = service;
            _mapper = mapper;
            _memberService = memberService;
        }

        // GET: api/teams/filter
        [HttpGet("filter")]
        [Authorize]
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
        [Authorize(Roles = "1")]
        public async Task<ActionResult<TeamDetailResponse>> GetById(long id)
        {

            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<TeamDetailResponse>(item));
        }

        // GET: api/teams/my-team
        [HttpGet("my-team")]
        [Authorize(Roles = "2,4,5")]
        public async Task<ActionResult<TeamDetailResponse>> GetMyTeamByToken([FromQuery] RoleListFilterRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var member = await _memberService.GetByIdAsync(memberId.Value);
            if (member == null)
                return Unauthorized("Không tìm thấy thông tin member từ token.");
            if (member.TeamId == null)
                return NotFound();
            var item = await _service.GetTeamsByTokenAsync(member.TeamId, request.Roles);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<TeamDetailResponse>(item));
        }

        // POST: api/teams
        [HttpPost]
        [Authorize(Roles ="1")]
        public async Task<ActionResult<TeamResponse>> Create(TeamCreateRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var created = await _service.CreateAsync(
                _mapper.Map<TeamBM>(request),memberId.Value);

            var response = _mapper.Map<TeamResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.TeamId },
                response);
        }

        // PUT: api/teams/5
        [HttpPut("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<TeamResponse>> Update(
            long id,
            TeamUpdateRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<TeamBM>(request),memberId.Value);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<TeamResponse>(updated));
        }

        // PUT: api/teams/5/leader
        //[HttpPut("{id:long}/leader")]
        //public async Task<ActionResult<TeamResponse>> AssignLeader(
        //    long id,
        //    TeamLeaderAssignRequest request)
        //{
        //    try
        //    {
        //        var updated = await _service.AssignLeaderAsync(id, request.LeaderMemberId);
        //        if (updated == null)
        //            return NotFound();

        //        return Ok(_mapper.Map<TeamResponse>(updated));
        //    }
        //    catch (ArgumentException ex)
        //    {
        //        return BadRequest(new { message = ex.Message });
        //    }
        //}

        // POST: api/team-members
        [HttpPost("/api/team-members")]
        [Authorize(Roles = "1")]
        public async Task<IActionResult> AddMembers([FromBody] TeamMemberAddRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            if (request?.MemberIds == null || request.MemberIds.Count == 0)
                return BadRequest(new { message = "Danh sách MemberIds là bắt buộc và không được để trống." });

            try
            {
                await _service.AddMembersAsync(request.TeamId, request.MemberIds,memberId.Value);
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // DELETE: api/team-members
        [HttpDelete("/api/team-members")]
        [Authorize(Roles = "1")]
        public async Task<IActionResult> RemoveMembers([FromBody] TeamMemberRemoveRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            if (request?.MemberIds == null || request.MemberIds.Count == 0)
                return BadRequest(new { message = "Danh sách MemberIds là bắt buộc và không được để trống." });

            try
            {
                await _service.RemoveMembersAsync(request.MemberIds,memberId.Value);
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // DELETE: api/teams/5
        [HttpDelete("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<IActionResult> Delete(long id)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var ok = await _service.DeleteAsync(id,memberId.Value);

            if (!ok)
                return NotFound();

            return NoContent();
        }

        //[HttpGet("member/{memberId:long}")]
        //public async Task<IActionResult> GetTeamByMemberId([FromRoute]long memberId)
        //{

        //    var result = await _service.GetTeamByMemberIdAsync(memberId);

        //    return Ok(_mapper.Map<TeamDetailResponse>(result));
        //}

        private long? GetMemberIdFromClaims()
        {
            var memberClaim = User.FindFirst("memberId");
            if (memberClaim == null)
                return null;

            return long.TryParse(memberClaim.Value, out var id) ? id : null;
        }
    }
}
