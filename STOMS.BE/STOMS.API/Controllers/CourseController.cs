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
        [Authorize]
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
                {
                    item.CourseSubjects = null;
                    item.Requests = null;
                }
            return Ok(response);
        }

        // GET: api/courses/1
        [HttpGet("{id:long}")]
        [Authorize]
        public async Task<ActionResult<CourseResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();
            var response = _mapper.Map<CourseResponse>(item);
            return Ok(response);
        }

        // POST: api/courses
        [HttpPost]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<CourseResponse>> Create(CourseCreateRequest? request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized(new { message = "Unauthorized" });
            if (request == null)
                return BadRequest(new { message = "Vui lòng điền đầy đủ tất cả thông tin." });

            if (string.IsNullOrWhiteSpace(request.CourseCode))
                return BadRequest(new { message = "Mã khóa học không được để trống" });

            if (string.IsNullOrWhiteSpace(request.CourseName))
                return BadRequest(new { message = "Tên khóa học không được để trống" });

            if (string.IsNullOrWhiteSpace(request.Description))
                return BadRequest(new { message = "Mô tả không được để trống." });

            if (request.CourseSubjects == null || request.CourseSubjects.Count == 0)
                return BadRequest(new { message = "Danh sách môn học là bắt buộc" });

            try
            {
                var created = await _service.CreateAsync(
                    _mapper.Map<CourseBM>(request), userId.Value);
                var response = _mapper.Map<CourseResponse>(created);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = response.CourseId },
                    response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // PUT: api/courses/5/deactivate
        [HttpPut("{id:long}/deactivate")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<CourseResponse>> Deactivate(long id)
        {

            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized(new { message = "Unauthorized" });
            try
            {
                var updated = await _service.DeactivateAsync(id, userId.Value);

                if (updated == null)
                    return NotFound(new { message = "Không tìm thấy khóa học" });

                return Ok(_mapper.Map<CourseResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }

        }

        // PUT: api/courses/5/activate
        [HttpPut("{id:long}/activate")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<CourseResponse>> Activate(long id)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            if (id <= 0)
                return BadRequest(new { message = "CourseId không hợp lệ" });
            var updated = await _service.ActivateAsync(id, userId.Value);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<CourseResponse>(updated));
        }

        // PUT: api/courses/5
        [HttpPut("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<CourseResponse>> Update(
            long id,
            CourseUpdateRequest? request)
        {
            try
            {
                if (id <= 0)
                    return BadRequest(new { message = "Id khóa học không hợp lệ." });

                var userId = GetUserIdFromClaims();
                if (userId == null)
                    return Unauthorized();

                if (request == null)
                    return BadRequest(new { message = "Vui lòng điền đầy đủ tất cả thông tin." });

                if (string.IsNullOrWhiteSpace(request.CourseCode))
                    return BadRequest(new { message = "Mã khóa học không được để trống" });

                if (string.IsNullOrWhiteSpace(request.CourseName))
                    return BadRequest(new { message = "Tên khóa học không được để trống" });

                if (string.IsNullOrWhiteSpace(request.Description))
                    return BadRequest(new { message = "Mô tả không được để trống." });

                var updated = await _service.UpdateAsync(
                    id,
                    _mapper.Map<CourseBM>(request), userId.Value);

                if (updated == null)
                    return NotFound(new { message = "Không tìm thấy khóa học" });

                return Ok(_mapper.Map<CourseResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                if (ex.Message == "Không tìm thấy khóa học")
                    return NotFound(new { message = ex.Message });
                return BadRequest(new { message = ex.Message });
            }


        }

        // DELETE: api/courses/5
        [HttpDelete("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<IActionResult> Delete(long id)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            var ok = await _service.DeleteAsync(id, userId.Value);

            if (!ok)
                return NotFound();

            return NoContent();
        }

        private long? GetUserIdFromClaims()
        {
            var userClaim = User.FindFirst("userId");
            if (userClaim == null)
                return null;

            return long.TryParse(userClaim.Value, out var id) ? id : null;
        }

    }
}
