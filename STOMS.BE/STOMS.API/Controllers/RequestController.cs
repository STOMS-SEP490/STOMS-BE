using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/requests")]
    public class RequestController : ControllerBase
    {
        private readonly IRequestService _service;
        private readonly IAttachmentService _attachmentService;
        private readonly IMemberService _memberService;
        private readonly IMapper _mapper;

        public RequestController(
            IRequestService service,
            IAttachmentService attachmentService,
            IMemberService memberService,
            IMapper mapper)
        {
            _service = service;
            _attachmentService = attachmentService;
            _memberService = memberService;
            _mapper = mapper;
        }

        // GET: api/requests/filter
        [Authorize]
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<RequestResponse>>> GetFilter([FromQuery] RequestFilterRequest request)
        {
            var filter = _mapper.Map<RequestFilterBM>(request);

            // Teacher/TA: chỉ xem request có session mà mình tham gia (dựa trên Assignments.StaffMemberId).
            var roleId = GetRoleIdFromClaims();
            if (roleId is 4 or 5)
            {
                var memberId = GetMemberIdFromClaims();
                if (memberId == null)
                    return Unauthorized();
                filter.ParticipatingMemberId = memberId.Value;
            }

            // Nếu có truyền IsMissingTaskReportForSessionsByMember (dù true/false) thì luôn scope theo memberId trong token
            // (vì các request trả về phải có ít nhất 1 session mà member đó tham gia).
            if (request.IsMissingTaskReportForSessionsByMember.HasValue)
            {
                var memberId = GetMemberIdFromClaims();
                if (memberId == null)
                    return Unauthorized();

                filter.MissingTaskReportMemberId = memberId;
            }

            if (request.IsNeedingStaffAssignment == true)
            {
                var memberId = GetMemberIdFromClaims();
                if (memberId == null)
                    return Unauthorized();

                filter.AssignedByMemberIdForFilter = memberId;
            }

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<RequestResponse>>(paged));
        }


        // GET: api/requests/{id}
        [HttpGet("{id:long}")]
        [Authorize]
        public async Task<ActionResult<RequestResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<RequestResponse>(item));
        }

        // POST: api/requests
        [HttpPost]
        [Authorize(Roles = "1,3")]
        public async Task<ActionResult<RequestResponse>> Create(RequestCreateRequest? request)
        {
            var roleClaim = User.FindFirst("roleId")?.Value;
            var memberClaim = User.FindFirst("memberId")?.Value;

            if (string.IsNullOrEmpty(roleClaim) || string.IsNullOrEmpty(memberClaim))
                return Unauthorized(new { message = "Token không hợp lệ." });

            if (roleClaim != "1" && roleClaim != "3")
                return StatusCode(403, "Chỉ role 1 hoặc 3 mới được tạo Request.");
                
            if (!long.TryParse(memberClaim, out var memberId))
                return Unauthorized(new { message = "Id thành viên không hợp lệ." });

            try
            {
                if (request == null)
                    return BadRequest(new { message = "Vui lòng điền đầy đủ tất cả thông tin." });

                var bm = _mapper.Map<RequestBM>(request);
                bm.ProgramCoordinatorId = memberId;

                var created = await _service.CreateAsync(bm);

                var response = _mapper.Map<RequestResponse>(created);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = response.RequestId },
                    response);
            }
            catch (ResourceNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        private long? GetMemberIdFromClaims()
        {
            var memberClaim = User.FindFirst("memberId");
            if (memberClaim == null)
                return null;

            return long.TryParse(memberClaim.Value, out var id) ? id : null;
        }

        private long? GetRoleIdFromClaims()
        {
            var claim = User.FindFirst("roleId");
            if (claim == null)
                return null;

            return long.TryParse(claim.Value, out var id) ? id : null;
        }



        // PUT: api/requests/{id}/cancel
        [HttpPut("{id:long}/cancel")]
        [Authorize(Roles = "1,3")]
        public async Task<ActionResult<RequestResponse>> Cancel(long id, [FromBody] RequestCancelRequest? body = null)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var reason = body?.Reason;
            var cancelled = await _service.CancelAsync(id, memberId.Value, reason);

            if (cancelled == null)
                return NotFound();

            return Ok(_mapper.Map<RequestResponse>(cancelled));
        }

        // PUT: api/requests/{id}/approve
        [HttpPut("{id:long}/approve")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult> Approve(long id, [FromBody] RequestApproveRequest? request = null)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            var isConfirmed = request?.IsConfirmed ?? false;

            try
            {
                // Nếu chưa confirm, trả về cảnh báo
                if (!isConfirmed)
                {
                    var warnings = await _service.CheckApprovalWarningsAsync(id);
                    if (warnings == null)
                        return NotFound(new { message = "Không tìm thấy yêu cầu này." });
                    
                    return Ok(_mapper.Map<RequestApprovalWarningResponse>(warnings));
                }

                // Nếu đã confirm, phê duyệt ngay
                var approved = await _service.ApproveAsync(id, memberId.Value);
                if (approved == null)
                    return NotFound(new { message = "Không tìm thấy yêu cầu này." });

                return Ok(_mapper.Map<RequestResponse>(approved));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        // PUT: api/requests/{id}/prepare-team-assignments
        [HttpPut("{id:long}/prepare-team-assignments")]
        [Authorize(Roles = "1,3")]
        public async Task<ActionResult<RequestResponse>> PrepareTeamAssignments(long id)
        {
            try
            {
                var result = await _service.PrepareTeamAssignmentsAsync(id);
                if (result == null)
                    return NotFound();
                return Ok(_mapper.Map<RequestResponse>(result));
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // PUT: api/requests/{id}/reject
        [HttpPut("{id:long}/reject")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<RequestResponse>> Reject(long id, [FromBody] RequestRejectRequest? body = null)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var reason = body?.Reason;

            var rejected = await _service.RejectAsync(id, reason, memberId.Value);

            if (rejected == null)
                return NotFound();

            return Ok(_mapper.Map<RequestResponse>(rejected));

        }

        // PUT: api/requests/{id}
        [HttpPut("{id:long}")]
        [Authorize(Roles = "1,3")]
        public async Task<ActionResult<RequestResponse>> Update(
            long id,
            RequestUpdateRequest request)
        {
            var roleClaim = User.FindFirst("roleId")?.Value;
            var memberClaim = User.FindFirst("memberId")?.Value;

            if (string.IsNullOrEmpty(roleClaim) || string.IsNullOrEmpty(memberClaim))
                return Unauthorized(new { message = "Token không hợp lệ." });

            if (roleClaim != "1" && roleClaim != "3")
                return StatusCode(403, new { message = "Chỉ Quản lý và Điều phối viên mới được sửa yêu cầu." });
                
            if (!long.TryParse(memberClaim, out var memberId))
                return Unauthorized(new { message = "Id thành viên không hợp lệ." });

            if (id <= 0)
                return BadRequest(new { message = "Id yêu cầu không hợp lệ." });

            try
            {
                var existing = await _service.GetByIdAsync(id, includeDetails: false);
                if (existing == null)
                    return NotFound(new { message = "Không tìm thấy yêu cầu." });

                if (existing.ProgramCoordinatorId != memberId)
                    return StatusCode(403, new { message = "Bạn không có quyền sửa yêu cầu của người khác." });

                var bm = _mapper.Map<RequestBM>(request);
                bm.ProgramCoordinatorId = memberId;

                var updated = await _service.UpdateAsync(id, bm);

                if (updated == null)
                    return NotFound(new { message = "Không tìm thấy yêu cầu." });

                return Ok(_mapper.Map<RequestResponse>(updated));
            }
            catch (ResourceNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // DELETE: api/requests/{id}
        [HttpDelete("{id:long}")]
        [Authorize(Roles = "1,3")]
        public async Task<IActionResult> Delete(long id)
        {
            var memberClaim = User.FindFirst("memberId")?.Value;

            if (string.IsNullOrEmpty(memberClaim))
                return Unauthorized(new { message = "Token không hợp lệ." });

            if (!long.TryParse(memberClaim, out var memberId))
                return Unauthorized(new { message = "Id thành viên không hợp lệ." });

            try
            {
                var ok = await _service.DeleteAsync(id, memberId);

                if (!ok)
                    return NotFound(new { message = "Không tìm thấy yêu cầu." });

                return NoContent();
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }
    }
}
