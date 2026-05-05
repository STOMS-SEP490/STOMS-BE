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
        [Authorize]

        public async Task<ActionResult<PagedResponse<CourseSubjectResponse>>> GetFilter([FromQuery] CourseSubjectFilterRequest request)
        {
            var filter = _mapper.Map<CourseSubjectBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            var response = _mapper.Map<PagedResponse<CourseSubjectResponse>>(paged);
            if (response?.Items != null)
                foreach (var item in response.Items)
                {
                    item.Course = null;
                    item.Subject = null;
                }
            return Ok(response);
        }

        // GET: api/course-subjects/1
        [HttpGet("{id:long}")]
        [Authorize]

        public async Task<ActionResult<CourseSubjectResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<CourseSubjectResponse>(item));
        }

        // POST: api/course-subjects
        //[HttpPost]
        //public async Task<ActionResult<CourseSubjectResponse>> Create(CourseSubjectCreateRequest request)
        //{
        //    var created = await _service.CreateAsync(
        //        _mapper.Map<CourseSubjectBM>(request));

        //    var response = _mapper.Map<CourseSubjectResponse>(created);

        //    return CreatedAtAction(
        //        nameof(GetById),
        //        new { id = response.CourseId },
        //        response);
        //}

        // POST: api/course-subjects/bulk
        [HttpPost("bulk")]
        [Authorize(Roles = "1")]

        public async Task<ActionResult<IReadOnlyList<CourseSubjectResponse>>> CreateManyForCourse(CourseSubjectBulkCreateRequest request)
        {
            if (request?.SubjectIds == null || request.SubjectIds.Count == 0)
                return Ok(Array.Empty<CourseSubjectResponse>());

            var created = await _service.CreateManyForCourseAsync(request.CourseId, request.SubjectIds);
            var response = created.Select(_mapper.Map<CourseSubjectResponse>).ToList();
            return Ok(response);
        }

        // DELETE: api/course-subjects/course/1/subjects — gỡ từ 1 đến nhiều môn khỏi khóa (body: { "subjectIds": [1, 2, 3] })
        //[HttpDelete("course/{courseId:long}/subjects")]
        //[Authorize(Roles = "1")]
        //public async Task<IActionResult> RemoveSubjectsFromCourse(long courseId, [FromBody] CourseSubjectBulkRemoveRequest request)
        //{
        //    var subjectIds = request?.SubjectIds ?? new List<long>();
        //    if (subjectIds.Count == 0)
        //        return BadRequest("subjectIds không được rỗng");
        //    var removed = await _service.RemoveSubjectsFromCourseAsync(courseId, subjectIds);
        //    return NoContent();
        //}

        // DELETE: api/course-subjects/course/1/subject/2 — gỡ một môn khỏi khóa (xóa CourseSubject)
        //[HttpDelete("course/{courseId:long}/subject/{subjectId:long}")]
        //[Authorize(Roles = "1")]
        //public async Task<IActionResult> RemoveSubjectFromCourse(long courseId, long subjectId)
        //{
        //    var ok = await _service.RemoveSubjectFromCourseAsync(courseId, subjectId);
        //    if (!ok)
        //        return NotFound();
        //    return NoContent();
        //}

        // PUT: api/course-subjects/course/1/subject/2/deactivate
        //[HttpPut("course/{courseId:long}/subject/{subjectId:long}/deactivate")]
        //[Authorize(Roles = "1")]
        //public async Task<ActionResult<CourseSubjectResponse>> Deactivate(long courseId, long subjectId)
        //{
        //    try
        //    {
        //        var updated = await _service.DeactivateAsync(courseId, subjectId);
        //        if (updated == null)
        //            return NotFound();
        //        return Ok(_mapper.Map<CourseSubjectResponse>(updated));
        //    }
        //    catch (ArgumentException ex)
        //    {
        //        return BadRequest(ex.Message);
        //    }
        //}

        // PUT: api/course-subjects/course/1/subject/2/activate
        //[HttpPut("course/{courseId:long}/subject/{subjectId:long}/activate")]
        //[Authorize(Roles = "1")]
        //public async Task<ActionResult<CourseSubjectResponse>> Activate(long courseId, long subjectId)
        //{
        //    var updated = await _service.ActivateAsync(courseId, subjectId);
        //    if (updated == null)
        //        return NotFound();
        //    return Ok(_mapper.Map<CourseSubjectResponse>(updated));
        //}

        // PUT: api/course-subjects/course/{courseId}/subjects/activate — bật nhiều môn trong khóa (body: { "subjectIds": [...] })
        [HttpPut("course/{courseId:long}/subjects/activate")]
        [Authorize(Roles = "1")]
        public async Task<IActionResult> ActivateMany(long courseId, [FromBody] CourseSubjectBulkRemoveRequest request)
        {
            var subjectIds = request?.SubjectIds ?? new List<long>();
            if (subjectIds.Count == 0)
                return BadRequest("subjectIds không được rỗng");
            await _service.ActivateManyAsync(courseId, subjectIds);
            return NoContent();
        }

        // PUT: api/course-subjects/course/{courseId}/subjects/deactivate — tắt nhiều môn trong khóa (body: { "subjectIds": [...] })
        [HttpPut("course/{courseId:long}/subjects/deactivate")]
        [Authorize(Roles = "1")]
        public async Task<IActionResult> DeactivateMany(long courseId, [FromBody] CourseSubjectBulkRemoveRequest request)
        {
            var subjectIds = request?.SubjectIds ?? new List<long>();
            if (subjectIds.Count == 0)
                return BadRequest("subjectIds không được rỗng");
            await _service.DeactivateManyAsync(courseId, subjectIds);
            return NoContent();
        }

        // DELETE: api/course-subjects/5
        //[HttpDelete("{id:long}")]
        //[Authorize(Roles = "1")]
        //public async Task<IActionResult> Delete(long id)
        //{
        //    var ok = await _service.DeleteAsync(id);

        //    if (!ok)
        //        return NotFound();

        //    return NoContent();
        //}
    }
}
