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

        // GET: api/team-topics/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<TeamTopicResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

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
                nameof(GetById),
                new { id = response.TeamId },
                response);
        }

        // DELETE: api/team-topics/5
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
