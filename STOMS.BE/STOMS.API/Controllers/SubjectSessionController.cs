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
    [Route("api/subject-sessions")]
    public class SubjectSessionController : ControllerBase
    {
        private readonly ISubjectSessionService _service;
        private readonly IMapper _mapper;

        public SubjectSessionController(
            ISubjectSessionService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/subject-sessions/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<SubjectSessionResponse>>> GetFilter([FromQuery] SubjectSessionFilterRequest request)
        {
            var filter = _mapper.Map<SubjectSessionBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            var response = _mapper.Map<PagedResponse<SubjectSessionResponse>>(paged);
            if (response.Items != null)
                foreach (var item in response.Items)
                    item.Subject = null;
            return Ok(response);
        }

        // GET: api/subject-sessions/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<SubjectSessionResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<SubjectSessionResponse>(item));
        }

        // POST: api/subject-sessions
        [HttpPost]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<SubjectSessionResponse>> Create(SubjectSessionCreateRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var created = await _service.CreateAsync(
                _mapper.Map<SubjectSessionBM>(request),memberId.Value);

            var response = _mapper.Map<SubjectSessionResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.SubjectSessionId },
                response);
        }

        // PUT: api/subject-sessions/5
        [HttpPut("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<SubjectSessionResponse>> Update(long id, SubjectSessionUpdateRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var updated = await _service.UpdateAsync(id, _mapper.Map<SubjectSessionBM>(request), memberId.Value);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<SubjectSessionResponse>(updated));
        }

        // DELETE: api/subject-sessions/5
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
        private long? GetMemberIdFromClaims()
        {
            var memberClaim = User.FindFirst("memberId");
            if (memberClaim == null)
                return null;

            return long.TryParse(memberClaim.Value, out var id) ? id : null;
        }
    }
}
