using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/team-topics")]
    public class TeamTopicController : ControllerBase
    {
        private readonly ITeamTopicService _service;
        private readonly IMapper _mapper;

        public TeamTopicController(
            ITeamTopicService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/team-topics/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<TeamTopicResponse>>> GetFilter([FromQuery] TeamTopicFilterRequest request)
        {
            var filter = _mapper.Map<TeamTopicBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<TeamTopicResponse>>(paged));
        }

        // GET: api/team-topics/team/{teamId}/topic/{topicId}
        [HttpGet("team/{teamId:long}/topic/{topicId:long}")]
        public async Task<ActionResult<TeamTopicResponse>> GetByCompositeKey(long teamId, long topicId)
        {
            var item = await _service.GetByCompositeKeyAsync(teamId, topicId);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<TeamTopicResponse>(item));
        }

        // POST: api/team-topics
        [HttpPost]
        public async Task<ActionResult<TeamTopicResponse>> Create(TeamTopicCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<TeamTopicBM>(request));

            var response = _mapper.Map<TeamTopicResponse>(created);

            return CreatedAtAction(
                nameof(GetByCompositeKey),
                new { teamId = response.TeamId, topicId = response.TopicId },
                response);
        }

        // POST: api/team-topics/bulk — gán nhiều topic cho một team
        [HttpPost("bulk")]
        public async Task<ActionResult<IReadOnlyList<TeamTopicResponse>>> CreateManyForTeam(TeamTopicBulkCreateRequest request)
        {
            if (request?.TopicIds == null || request.TopicIds.Count == 0)
                return Ok(Array.Empty<TeamTopicResponse>());

            try
            {
                var created = await _service.CreateManyForTeamAsync(request.TeamId, request.TopicIds);
                var response = created.Select(_mapper.Map<TeamTopicResponse>).ToList();
                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // DELETE: api/team-topics/team/{teamId}/topics — gỡ từ 1 đến nhiều topic khỏi team (body: { "topicIds": [1,2,3] })
        [HttpDelete("team/{teamId:long}/topics")]
        public async Task<IActionResult> RemoveTopicsFromTeam(long teamId, [FromBody] TeamTopicBulkRemoveRequest request)
        {
            var topicIds = request?.TopicIds ?? new List<long>();
            if (topicIds.Count == 0)
                return BadRequest(new { message = "topicIds không được rỗng" });

            try
            {
                await _service.RemoveTopicsFromTeamAsync(teamId, topicIds);
                return NoContent();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // PATCH: api/team-topics/team/{teamId}/topic/{topicId}/reactivate - set IsActive = true
        [HttpPatch("team/{teamId:long}/topic/{topicId:long}/reactivate")]
        public async Task<ActionResult<TeamTopicResponse>> Reactivate(long teamId, long topicId)
        {
            var reactivated = await _service.ReactivateByCompositeKeyAsync(teamId, topicId);

            if (reactivated == null)
                return NotFound();

            return Ok(_mapper.Map<TeamTopicResponse>(reactivated));
        }

        // DELETE: api/team-topics/{teamId}?topicId={topicId} - soft delete (IsActive = false)
        [HttpDelete("{teamId:long}")]
        public async Task<IActionResult> Delete(long teamId, [FromQuery] long topicId)
        {
            var ok = await _service.DeleteByCompositeKeyAsync(teamId, topicId);

            if (!ok)
                return NotFound();

            return NoContent();
        }

        // PUT: api/team-topics/team/{teamId}/topics/activate — bật nhiều topic của team (body: { "topicIds": [...] })
        [HttpPut("team/{teamId:long}/topics/activate")]
        public async Task<IActionResult> ActivateMany(long teamId, [FromBody] TeamTopicBulkRemoveRequest request)
        {
            var topicIds = request?.TopicIds ?? new List<long>();
            if (topicIds.Count == 0)
                return BadRequest(new { message = "topicIds không được rỗng" });
            await _service.ActivateManyAsync(teamId, topicIds);
            return NoContent();
        }

        // PUT: api/team-topics/team/{teamId}/topics/deactivate — tắt nhiều topic của team (body: { "topicIds": [...] })
        [HttpPut("team/{teamId:long}/topics/deactivate")]
        public async Task<IActionResult> DeactivateMany(long teamId, [FromBody] TeamTopicBulkRemoveRequest request)
        {
            var topicIds = request?.TopicIds ?? new List<long>();
            if (topicIds.Count == 0)
                return BadRequest(new { message = "topicIds không được rỗng" });
            await _service.DeactivateManyAsync(teamId, topicIds);
            return NoContent();
        }
    }
}
