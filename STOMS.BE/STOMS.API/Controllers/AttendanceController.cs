using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/attendances")]
    public class AttendanceController : ControllerBase
    {
        private readonly IAttendanceService _service;
        private readonly IMapper _mapper;

        public AttendanceController(
            IAttendanceService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/attendances/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<AttendanceResponse>>> GetFilter([FromQuery] AttendanceFilterRequest request)
        {
            var filter = _mapper.Map<AttendanceBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<AttendanceResponse>>(paged));
        }

        // GET: api/attendances/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<AttendanceResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<AttendanceResponse>(item));
        }

        // POST: api/attendances
        [HttpPost]
        public async Task<ActionResult<AttendanceResponse>> Create(AttendanceCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<AttendanceBM>(request));

            var response = _mapper.Map<AttendanceResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.AttendanceId },
                response);
        }

        // PUT: api/attendances/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<AttendanceResponse>> Update(
            long id,
            AttendanceUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<AttendanceBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<AttendanceResponse>(updated));
        }

        // DELETE: api/attendances/5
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
