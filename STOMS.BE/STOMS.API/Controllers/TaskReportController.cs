using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/task-reports")]
    public class TaskReportController : ControllerBase
    {
        private readonly ITaskReportService _service;
        private readonly IMapper _mapper;

        public TaskReportController(
            ITaskReportService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/task-reports/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<TaskReportResponse>>> GetFilter([FromQuery] TaskReportFilterRequest request)
        {
            var filter = _mapper.Map<TaskReportBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<TaskReportResponse>>(paged));
        }

        // GET: api/task-reports/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<TaskReportResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<TaskReportResponse>(item));
        }

        // POST: api/task-reports
        [HttpPost]
        public async Task<ActionResult<TaskReportResponse>> Create(TaskReportCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<TaskReportBM>(request));

            var response = _mapper.Map<TaskReportResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.TaskReportId },
                response);
        }

        // PUT: api/task-reports/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<TaskReportResponse>> Update(
            long id,
            TaskReportUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<TaskReportBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<TaskReportResponse>(updated));
        }

        // DELETE: api/task-reports/5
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
