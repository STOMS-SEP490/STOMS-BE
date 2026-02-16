using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/subject-skills")]
    public class SubjectSkillController : ControllerBase
    {
        private readonly ISubjectSkillService _service;
        private readonly IMapper _mapper;

        public SubjectSkillController(
            ISubjectSkillService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/subject-skills/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<SubjectSkillResponse>>> GetFilter([FromQuery] SubjectSkillFilterRequest request)
        {
            var filter = _mapper.Map<SubjectSkillBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<SubjectSkillResponse>>(paged));
        }

        // GET: api/subject-skills/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<SubjectSkillResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<SubjectSkillResponse>(item));
        }

        // POST: api/subject-skills
        [HttpPost]
        public async Task<ActionResult<SubjectSkillResponse>> Create(SubjectSkillCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<SubjectSkillBM>(request));

            var response = _mapper.Map<SubjectSkillResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.SubjectId },
                response);
        }

        // DELETE: api/subject-skills/5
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
