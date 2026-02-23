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

        // DELETE: api/team-topics/{id}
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
