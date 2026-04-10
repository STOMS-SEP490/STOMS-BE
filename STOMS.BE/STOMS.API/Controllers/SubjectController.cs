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
    [Route("api/subjects")]
    public class SubjectController : ControllerBase
    {
        private readonly ISubjectService _service;
        private readonly IMapper _mapper;

        public SubjectController(
            ISubjectService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/subjects/filter
        [HttpGet("filter")]
        [Authorize]
        public async Task<ActionResult<PagedResponse<SubjectResponse>>> GetFilter([FromQuery] SubjectFilterRequest request)
        {
            var filter = _mapper.Map<SubjectBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            var response = _mapper.Map<PagedResponse<SubjectResponse>>(paged);
            if (response.Items != null)
                foreach (var item in response.Items)
                {
                    item.SubjectSessions = null;
                    item.CourseSubjects = null;
                    item.Requests = null;

                }
            return Ok(response);
        }

        // GET: api/subjects/1
        [HttpGet("{id:long}")]
        [Authorize]
        public async Task<ActionResult<SubjectResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<SubjectResponse>(item));
        }

        // POST: api/subjects
        [HttpPost]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<SubjectResponse>> Create(SubjectCreateRequest? request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            if (request == null)
                return BadRequest(new { message = "Vui lòng điền đầy đủ tất cả thông tin." });

            if (string.IsNullOrWhiteSpace(request.SubjectCode))
                return BadRequest(new { message = "Mã môn học không được để trống" });

            if (string.IsNullOrWhiteSpace(request.SubjectName))
                return BadRequest(new { message = "Tên môn học không được để trống" });

            if (string.IsNullOrWhiteSpace(request.Description))
                return BadRequest(new { message = "Mô tả không được để trống." });

            if (request.SubjectSessions == null || request.SubjectSessions.Count == 0)
                return BadRequest(new { message = "Danh sách buổi học là bắt buộc" });

            foreach (var s in request.SubjectSessions)
            {
                if (!s.Duration.HasValue)
                    return BadRequest(new { message = "Thời lượng (Duration) là bắt buộc" });
            }

            try
            {
                var created = await _service.CreateAsync(
                    _mapper.Map<SubjectBM>(request), memberId.Value);

                var response = _mapper.Map<SubjectResponse>(created);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = response.SubjectId },
                    response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // PUT: api/subjects/5/deactivate
        [HttpPut("{id:long}/deactivate")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<SubjectResponse>> Deactivate(long id)
        {
            try
            {
                var memberId = GetMemberIdFromClaims();
                if (memberId == null)
                    return Unauthorized();
                var updated = await _service.DeactivateAsync(id,memberId.Value);

                if (updated == null)
                    return NotFound(new { message = "Không tìm thấy môn học" });

                return Ok(_mapper.Map<SubjectResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // PUT: api/subjects/5/activate
        [HttpPut("{id:long}/activate")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<SubjectResponse>> Activate(long id)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            if (id <= 0)
                return BadRequest(new { message = "Id môn học không hợp lệ." });
            var updated = await _service.ActivateAsync(id, memberId.Value);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<SubjectResponse>(updated));
        }

        // PUT: api/subjects/5/topic
        //[HttpPut("{id:long}/topic")]
        //public async Task<ActionResult<SubjectResponse>> AssignTopic(long id, SubjectAssignTopicRequest request)
        //{
        //    var updated = await _service.AssignTopicAsync(id, request?.TopicId);

        //    if (updated == null)
        //        return NotFound();

        //    return Ok(_mapper.Map<SubjectResponse>(updated));
        //}

        // PUT: api/subjects/5
        [HttpPut("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<SubjectResponse>> Update(
            long id,
            SubjectUpdateRequest? request)
        {
            try
            {
                if (id <= 0)
                    return BadRequest(new { message = "Id môn học không hợp lệ." });

                var memberId = GetMemberIdFromClaims();
                if (memberId == null)
                    return Unauthorized();

                if (request == null)
                    return BadRequest(new { message = "Vui lòng điền đầy đủ tất cả thông tin." });

                if (string.IsNullOrWhiteSpace(request.SubjectCode))
                    return BadRequest(new { message = "Mã môn học không được để trống" });

                if (string.IsNullOrWhiteSpace(request.SubjectName))
                    return BadRequest(new { message = "Tên môn học không được để trống" });

                if (string.IsNullOrWhiteSpace(request.Description))
                    return BadRequest(new { message = "Mô tả không được để trống." });

                var updated = await _service.UpdateAsync(
                    id,
                    _mapper.Map<SubjectBM>(request),memberId.Value);

                if (updated == null)
                    return NotFound(new { message = "Không tìm thấy môn học" });

                return Ok(_mapper.Map<SubjectResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // DELETE: api/subjects/5
        [HttpDelete("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<IActionResult> Delete(long id)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var ok = await _service.DeleteAsync(id, memberId.Value);
            
            if (!ok)
                return NotFound();

            return NoContent();
        }

        private long? GetMemberIdFromClaims()
        {
            var memberClaim = User.FindFirst("memberId");
            if (memberClaim == null)
                return null;

            return long.TryParse(memberClaim.Value, out var id) ? id : null;
        }
    }
}
