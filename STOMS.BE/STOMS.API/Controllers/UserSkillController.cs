using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/user-skills")]
    public class UserSkillController : ControllerBase
    {
        private readonly IUserSkillService _service;
        private readonly IMapper _mapper;

        public UserSkillController(
            IUserSkillService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/user-skills/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<UserSkillResponse>>> GetFilter([FromQuery] UserSkillFilterRequest request)
        {
            var filter = _mapper.Map<UserSkillBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<UserSkillResponse>>(paged));
        }

        // GET: api/user-skills/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<UserSkillResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<UserSkillResponse>(item));
        }

        // POST: api/user-skills
        [HttpPost]
        public async Task<ActionResult<UserSkillResponse>> Create(UserSkillCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<UserSkillBM>(request));

            var response = _mapper.Map<UserSkillResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.UserId },
                response);
        }

        // DELETE: api/user-skills/5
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
