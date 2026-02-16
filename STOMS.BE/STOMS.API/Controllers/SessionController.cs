using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/sessions")]
    public class SessionController : ControllerBase
    {
        private readonly ISessionService _service;
        private readonly IMapper _mapper;

        public SessionController(
            ISessionService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/sessions/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<SessionResponse>>> GetFilter([FromQuery] SessionFilterRequest request)
        {
            var filter = _mapper.Map<SessionBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<SessionResponse>>(paged));
        }

        // GET: api/sessions/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<SessionResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<SessionResponse>(item));
        }

        // POST: api/sessions
        [HttpPost]
        public async Task<ActionResult<SessionResponse>> Create(SessionCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<SessionBM>(request));

            var response = _mapper.Map<SessionResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.SessionId },
                response);
        }

        // PUT: api/sessions/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<SessionResponse>> Update(
            long id,
            SessionUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<SessionBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<SessionResponse>(updated));
        }

        // DELETE: api/sessions/5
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
