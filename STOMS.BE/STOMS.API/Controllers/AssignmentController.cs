using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/assignments")]
    public class AssignmentsController : ControllerBase
    {
        private readonly IAssignmentService _service;
        private readonly IMapper _mapper;

        public AssignmentsController(
            IAssignmentService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/Assignments/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<AssignmentResponse>>> GetFilter([FromQuery] AssignmentFilterRequest request)
        {
            var filter = _mapper.Map<AssignmentBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<AssignmentResponse>>(paged));
        }

        // GET: api/assignments/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<AssignmentResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<AssignmentResponse>(item));
        }

        // POST: api/assignments
        [HttpPost]
        public async Task<ActionResult<AssignmentResponse>> Create(AssignmentCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<AssignmentBM>(request));

            var response = _mapper.Map<AssignmentResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.AssignmentId },
                response);
        }

        // PUT: api/assignments/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<AssignmentResponse>> Update(
            long id,
            AssignmentUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<AssignmentBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<AssignmentResponse>(updated));
        }

        // DELETE: api/assignments/5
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
