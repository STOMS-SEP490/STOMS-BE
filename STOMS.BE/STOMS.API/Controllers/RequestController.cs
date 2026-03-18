using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/requests")]
    public class RequestController : ControllerBase
    {
        private readonly IRequestService _service;
        private readonly IAttachmentService _attachmentService;
        private readonly IMapper _mapper;

        public RequestController(
            IRequestService service,
            IAttachmentService attachmentService,
            IMapper mapper)
        {
            _service = service;
            _attachmentService = attachmentService;
            _mapper = mapper;
        }

        // GET: api/requests/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<RequestResponse>>> GetFilter([FromQuery] RequestFilterRequest request)
        {
            var filter = _mapper.Map<RequestBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<RequestResponse>>(paged));
        }

        // GET: api/teams/{teamId}/requests
        [HttpGet("~/api/teams/{teamId:long}/requests")]
        public async Task<ActionResult<PagedResponse<RequestResponse>>> GetByTeam(
            long teamId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            try
            {
                var paged = await _service.GetPagedByTeamAsync(teamId, pageNumber, pageSize);
                return Ok(_mapper.Map<PagedResponse<RequestResponse>>(paged));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // GET: api/requests/{id}
        [HttpGet("{id:long}")]
        public async Task<ActionResult<RequestResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<RequestResponse>(item));
        }

        // POST: api/requests
        [HttpPost]
        public async Task<ActionResult<RequestResponse>> Create(RequestCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<RequestBM>(request));

            var response = _mapper.Map<RequestResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.RequestId },
                response);
        }

        // POST: api/requests/{id}/attachments
        // Nhận file upload, backend upload Cloudinary rồi lưu url xuống DB.
        // uploadedByMemberId lấy từ JWT token, FE không cần truyền xuống.
        [HttpPost("{id:long}/attachments")]
        [Consumes("multipart/form-data")]
        [Authorize]
        public async Task<ActionResult<IReadOnlyList<AttachmentResponse>>> UploadAttachments(
            long id,
            [FromForm] List<IFormFile> files)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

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

                var results = new List<AttachmentBM>();
                try
                {
                    results = (await _attachmentService.UploadForRequestAsync(id, memberId.Value, payload))
                        .ToList();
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

        private long? GetMemberIdFromClaims()
        {
            var memberClaim = User.FindFirst("memberId");
            if (memberClaim == null)
                return null;

            return long.TryParse(memberClaim.Value, out var id) ? id : null;
        }

        // PUT: api/requests/{id}/cancel
        [HttpPut("{id:long}/cancel")]
        public async Task<ActionResult<RequestResponse>> Cancel(long id, [FromBody] RequestCancelRequest? body = null)
        {
            var reason = body?.Reason;
            var cancelled = await _service.CancelAsync(id, reason);

            if (cancelled == null)
                return NotFound();

            return Ok(_mapper.Map<RequestResponse>(cancelled));
        }

        // PUT: api/requests/{id}/approve
        [HttpPut("{id:long}/approve")]
        public async Task<ActionResult<RequestResponse>> Approve(long id, [FromBody] RequestApproveRequest? body = null)
        {
            var approvedByMemberId = body?.ApprovedByMemberId;
            var approved = await _service.ApproveAsync(id, approvedByMemberId);

            if (approved == null)
                return NotFound();

            return Ok(_mapper.Map<RequestResponse>(approved));
        }

        // PUT: api/requests/{id}/reject
        [HttpPut("{id:long}/reject")]
        public async Task<ActionResult<RequestResponse>> Reject(long id, [FromBody] RequestRejectRequest? body = null)
        {
            var reason = body?.Reason;
            var approvedByMemberId = body?.ApprovedByMemberId;
            try
            {
                var rejected = await _service.RejectAsync(id, reason, approvedByMemberId);

                if (rejected == null)
                    return NotFound();

                return Ok(_mapper.Map<RequestResponse>(rejected));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/requests/{id}
        [HttpPut("{id:long}")]
        public async Task<ActionResult<RequestResponse>> Update(
            long id,
            RequestUpdateRequest request)
        {
            try
            {
                var updated = await _service.UpdateAsync(
                    id,
                    _mapper.Map<RequestBM>(request));

                if (updated == null)
                    return NotFound();

                return Ok(_mapper.Map<RequestResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // DELETE: api/requests/{id}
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
