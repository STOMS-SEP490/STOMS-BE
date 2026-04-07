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
    [Route("api/skills")]
    public class SkillController : ControllerBase
    {
        private readonly ISkillService _service;
        private readonly IMapper _mapper;

        public SkillController(
            ISkillService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/skills/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<SkillResponse>>> GetFilter([FromQuery] SkillFilterRequest request)
        {
            var filter = _mapper.Map<SkillBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<SkillResponse>>(paged));
        }

        // GET: api/skills/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<SkillResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<SkillResponse>(item));
        }

        private long? GetMemberIdFromClaims()
        {
            var memberClaim = User.FindFirst("memberId");
            if (memberClaim == null)
                return null;

            return long.TryParse(memberClaim.Value, out var id) ? id : null;
        }

        // POST: api/skills
        [HttpPost]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<SkillResponse>> Create(SkillCreateRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var created = await _service.CreateAsync(
                _mapper.Map<SkillBM>(request),memberId.Value);

            var response = _mapper.Map<SkillResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.SkillId },
                response);
        }

        // PUT: api/skills/5
        [HttpPut("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<SkillResponse>> Update(
            long id,
            SkillUpdateRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<SkillBM>(request),memberId.Value);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<SkillResponse>(updated));
        }

        // PUT: api/skills/5/activate
        [HttpPut("{id:long}/activate")]
        [Authorize(Roles = "1")]

        public async Task<ActionResult<SkillResponse>> Activate(long id)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var updated = await _service.ActivateAsync(id,memberId.Value);
            if (updated == null)
                return NotFound();
            return Ok(_mapper.Map<SkillResponse>(updated));
        }

        // PUT: api/skills/5/deactivate
        [HttpPut("{id:long}/deactivate")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<SkillResponse>> Deactivate(long id)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var updated = await _service.DeactivateAsync(id,memberId.Value);
            if (updated == null)
                return NotFound();
            return Ok(_mapper.Map<SkillResponse>(updated));
        }

        // DELETE: api/skills/5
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
    }
}
