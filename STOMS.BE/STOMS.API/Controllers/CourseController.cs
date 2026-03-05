using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/courses")]
    public class CourseController : ControllerBase
    {
        private readonly ICourseService _service;
        private readonly IMapper _mapper;

        public CourseController(
            ICourseService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/courses/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<CourseResponse>>> GetFilter([FromQuery] CourseFilterRequest request)
        {
            var filter = _mapper.Map<CourseBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            var response = _mapper.Map<PagedResponse<CourseResponse>>(paged);
            if (response?.Items != null)
                foreach (var item in response.Items)
                    item.CourseSubjects = null;
            return Ok(response);
        }

        // GET: api/courses/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<CourseResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<CourseResponse>(item));
        }

        // POST: api/courses
        [HttpPost]
        public async Task<ActionResult<CourseResponse>> Create(CourseCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<CourseBM>(request));

            var response = _mapper.Map<CourseResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.CourseId },
                response);
        }

        // PUT: api/courses/5/deactivate
        [HttpPut("{id:long}/deactivate")]
        public async Task<ActionResult<CourseResponse>> Deactivate(long id)
        {
            try
            {
                var updated = await _service.DeactivateAsync(id);

                if (updated == null)
                    return NotFound();

                return Ok(_mapper.Map<CourseResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/courses/5/activate
        [HttpPut("{id:long}/activate")]
        public async Task<ActionResult<CourseResponse>> Activate(long id)
        {
            var updated = await _service.ActivateAsync(id);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<CourseResponse>(updated));
        }

        // PUT: api/courses/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<CourseResponse>> Update(
            long id,
            CourseUpdateRequest request)
        {
            try
            {
                var updated = await _service.UpdateAsync(
                    id,
                    _mapper.Map<CourseBM>(request));

                if (updated == null)
                    return NotFound();

                return Ok(_mapper.Map<CourseResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // DELETE: api/courses/5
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
