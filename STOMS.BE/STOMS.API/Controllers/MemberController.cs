using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/members")]
    public class MemberController : ControllerBase
    {
        private readonly IMemberService _service;
        private readonly IMapper _mapper;

        public MemberController(
            IMemberService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/members/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<MemberResponse>>> GetFilter([FromQuery] MemberFilterRequest request)
        {
            var filter = _mapper.Map<MemberBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<MemberResponse>>(paged));
        }

        // GET: api/members/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<MemberResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<MemberResponse>(item));
        }

        // POST: api/members
        [HttpPost]
        public async Task<ActionResult<MemberResponse>> Create(MemberCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<MemberBM>(request));

            var response = _mapper.Map<MemberResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.MemberId },
                response);
        }

        // PUT: api/members/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<MemberResponse>> Update(
            long id,
            MemberUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<MemberBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<MemberResponse>(updated));
        }

        // DELETE: api/members/5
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
