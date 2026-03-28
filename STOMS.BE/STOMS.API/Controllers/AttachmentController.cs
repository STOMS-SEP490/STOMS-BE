using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/attachments")]
    public class AttachmentController : ControllerBase
    {
        private readonly IAttachmentService _service;
        private readonly IMapper _mapper;

        public AttachmentController(
            IAttachmentService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/attachments/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<AttachmentResponse>>> GetFilter([FromQuery] AttachmentFilterRequest request)
        {
            var filter = _mapper.Map<AttachmentBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<AttachmentResponse>>(paged));
        }

        // GET: api/attachments/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<AttachmentResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<AttachmentResponse>(item));
        }

        // POST: api/attachments
        [HttpPost]
        public async Task<ActionResult<AttachmentResponse>> Create(AttachmentCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<AttachmentBM>(request));

            var response = _mapper.Map<AttachmentResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.AttachmentId },
                response);
        }

        // PUT: api/attachments/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<AttachmentResponse>> Update(
            long id,
            AttachmentUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<AttachmentBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<AttachmentResponse>(updated));
        }

        // DELETE: api/attachments/5
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var ok = await _service.DeleteAsync(id);

            if (!ok)
                return NotFound();

            return NoContent();
        }

        // POST: api/attachments/requests/{id}
        [HttpPost("requests/{id:long}")]
        [Authorize]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<IReadOnlyList<AttachmentResponse>>> UploadAttachmentsForRequest(
            long id,
            [FromForm] List<IFormFile> files)
        {
            var memberClaim = User.FindFirst("memberId")?.Value;
            if (string.IsNullOrEmpty(memberClaim) || !long.TryParse(memberClaim, out var memberId))
                return Unauthorized("Token không chứa memberId hợp lệ.");

            if (files == null || files.Count == 0)
                return BadRequest("Danh sách file đính kèm không được để trống.");

            try
            {
                var payload = new List<(System.IO.Stream Stream, string FileName, string ContentType, long Length)>();
                foreach (var f in files)
                {
                    if (f == null)
                        continue;
                    payload.Add((f.OpenReadStream(), f.FileName, f.ContentType ?? string.Empty, f.Length));
                }

                // Dispose streams after upload
                var results = new List<AttachmentBM>();
                try
                {
                    results = (await _service.UploadForRequestAsync(id, memberId, payload)).ToList();
                }
                finally
                {
                    foreach (var p in payload)
                    {
                        try { p.Stream.Dispose(); } catch { /* ignore */ }
                    }
                }

                return Ok(_mapper.Map<IReadOnlyList<AttachmentResponse>>(results));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/attachments/requests/{id} — đồng bộ danh sách:
        // - keepAttachmentIds: các AttachmentId cần giữ (lấy từ DB/API; không cần upload lại file trên Cloudinary).
        // - files: file mới upload thêm (có thể rỗng nếu chỉ xóa bớt hoặc xóa hết).
        // Trường hợp chỉ bổ sung không xóa: dùng POST cùng route, hoặc PUT với keepAttachmentIds = toàn bộ Id hiện có.
        [HttpPut("requests/{id:long}")]
        [Authorize]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<IReadOnlyList<AttachmentResponse>>> SyncAttachmentsForRequest(
            long id,
            [FromForm] List<long>? keepAttachmentIds,
            [FromForm] List<IFormFile>? files)
        {
            var memberClaim = User.FindFirst("memberId")?.Value;
            if (string.IsNullOrEmpty(memberClaim) || !long.TryParse(memberClaim, out var memberId))
                return Unauthorized("Token không chứa memberId hợp lệ.");

            try
            {
                var payload = new List<(System.IO.Stream Stream, string FileName, string ContentType, long Length)>();
                if (files != null)
                {
                    foreach (var f in files)
                    {
                        if (f == null || f.Length <= 0)
                            continue;
                        payload.Add((f.OpenReadStream(), f.FileName, f.ContentType ?? string.Empty, f.Length));
                    }
                }

                IReadOnlyList<AttachmentBM> results;
                try
                {
                    results = await _service.SyncAttachmentsForRequestAsync(id, memberId, keepAttachmentIds, payload);
                }
                finally
                {
                    foreach (var p in payload)
                    {
                        try { p.Stream.Dispose(); } catch { /* ignore */ }
                    }
                }

                return Ok(_mapper.Map<IReadOnlyList<AttachmentResponse>>(results));
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
