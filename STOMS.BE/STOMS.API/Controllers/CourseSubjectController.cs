using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/course-subjects")]
    public class CourseSubjectController : ControllerBase
    {
        private readonly ICourseSubjectService _service;
        private readonly IMapper _mapper;

        public CourseSubjectController(
            ICourseSubjectService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/course-subjects/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<CourseSubjectResponse>>> GetFilter([FromQuery] CourseSubjectFilterRequest request)
        {
            var filter = _mapper.Map<CourseSubjectBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<CourseSubjectResponse>>(paged));
        }

        // GET: api/course-subjects/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<CourseSubjectResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<CourseSubjectResponse>(item));
        }

        // POST: api/course-subjects
        [HttpPost]
        public async Task<ActionResult<CourseSubjectResponse>> Create(CourseSubjectCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<CourseSubjectBM>(request));

            var response = _mapper.Map<CourseSubjectResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.CourseId },
                response);
        }

        // DELETE: api/course-subjects/5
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
