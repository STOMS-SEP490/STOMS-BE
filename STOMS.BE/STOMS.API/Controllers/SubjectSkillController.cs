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

            var response = _mapper.Map<PagedResponse<SubjectSkillResponse>>(paged);
            if (response?.Items != null)
                foreach (var item in response.Items)
                {
                    item.Skill = null;
                    item.Subject = null;
                }
            return Ok(response);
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

        // POST: api/subject-skills/bulk — gán nhiều skill cho một subject
        [HttpPost("bulk")]
        public async Task<ActionResult<IReadOnlyList<SubjectSkillResponse>>> CreateManyForSubject(SubjectSkillBulkCreateRequest request)
        {
            if (request?.SkillIds == null || request.SkillIds.Count == 0)
                return Ok(Array.Empty<SubjectSkillResponse>());

            var created = await _service.CreateManyForSubjectAsync(request.SubjectId, request.SkillIds);
            var response = created.Select(_mapper.Map<SubjectSkillResponse>).ToList();
            return Ok(response);
        }

        // DELETE: api/subject-skills/subject/1/skills — gỡ từ 1 đến nhiều skill khỏi môn (body: { "skillIds": [1, 2, 3] })
        [HttpDelete("subject/{subjectId:long}/skills")]
        public async Task<IActionResult> RemoveSkillsFromSubject(long subjectId, [FromBody] SubjectSkillBulkRemoveRequest request)
        {
            var skillIds = request?.SkillIds ?? new List<long>();
            if (skillIds.Count == 0)
                return BadRequest("skillIds không được rỗng");
            await _service.RemoveSkillsFromSubjectAsync(subjectId, skillIds);
            return NoContent();
        }

        // DELETE: api/subject-skills/subject/1/skill/2 — gỡ một skill khỏi môn
        [HttpDelete("subject/{subjectId:long}/skill/{skillId:long}")]
        public async Task<IActionResult> RemoveSkillFromSubject(long subjectId, long skillId)
        {
            var ok = await _service.RemoveSkillFromSubjectAsync(subjectId, skillId);
            if (!ok)
                return NotFound();
            return NoContent();
        }

        // PUT: api/subject-skills/subject/1/skill/2/deactivate
        [HttpPut("subject/{subjectId:long}/skill/{skillId:long}/deactivate")]
        public async Task<ActionResult<SubjectSkillResponse>> Deactivate(long subjectId, long skillId)
        {
            try
            {
                var updated = await _service.DeactivateAsync(subjectId, skillId);
                if (updated == null)
                    return NotFound();
                return Ok(_mapper.Map<SubjectSkillResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/subject-skills/subject/1/skills/deactivate — tắt nhiều skill của môn (body: { "skillIds": [1,2,3] })
        [HttpPut("subject/{subjectId:long}/skills/deactivate")]
        public async Task<IActionResult> DeactivateMany(long subjectId, [FromBody] SubjectSkillBulkRemoveRequest request)
        {
            var skillIds = request?.SkillIds ?? new List<long>();
            if (skillIds.Count == 0)
                return BadRequest("skillIds không được rỗng");

            await _service.DeactivateManyAsync(subjectId, skillIds);
            return NoContent();
        }

        // PUT: api/subject-skills/subject/1/skill/2/activate
        [HttpPut("subject/{subjectId:long}/skill/{skillId:long}/activate")]
        public async Task<ActionResult<SubjectSkillResponse>> Activate(long subjectId, long skillId)
        {
            var updated = await _service.ActivateAsync(subjectId, skillId);
            if (updated == null)
                return NotFound();
            return Ok(_mapper.Map<SubjectSkillResponse>(updated));
        }

        // PUT: api/subject-skills/subject/1/skills/activate — bật nhiều skill của môn (body: { "skillIds": [1,2,3] })
        [HttpPut("subject/{subjectId:long}/skills/activate")]
        public async Task<IActionResult> ActivateMany(long subjectId, [FromBody] SubjectSkillBulkRemoveRequest request)
        {
            var skillIds = request?.SkillIds ?? new List<long>();
            if (skillIds.Count == 0)
                return BadRequest("skillIds không được rỗng");

            await _service.ActivateManyAsync(subjectId, skillIds);
            return NoContent();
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
