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
    [Route("api/assignments")]
    public class AssignmentsController : ControllerBase
    {
        private readonly IAssignmentService _service;
        private readonly ISessionService _sessionService;
        private readonly IMapper _mapper;

        public AssignmentsController(
            IAssignmentService service,
            ISessionService sessionService,
            IMapper mapper)
        {
            _service = service;
            _sessionService = sessionService;
            _mapper = mapper;
        }

        // GET: api/assignments/filter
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

        // PUT: api/assignments/session/5/assign-members
        [HttpPut("session/{sessionId:long}/assign-members")]
        [Authorize]
        public async Task<ActionResult<List<AssignmentResponse>>> AssignMembers(
            long sessionId,
            [FromBody] AssignMembersRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            if (request == null || request.Items == null || !request.Items.Any())
                return BadRequest("Danh sách phân công không được để trống.");

            try
            {
                var items = _mapper.Map<IReadOnlyList<AssignMemberItemBM>>(request.Items);
                var result = await _service.AssignMembersAsync(sessionId, items, memberId.Value);
                return Ok(_mapper.Map<List<AssignmentResponse>>(result));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // GET: api/assignments/5/suggest-staff
        [HttpGet("{assignmentId:long}/suggest-staff")]
        [Authorize(Roles = "2")]
        public async Task<ActionResult<IReadOnlyList<SuggestedStaffResponse>>> SuggestStaff(long assignmentId)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            try
            {
                var suggestions = await _service.SuggestStaffAsync(assignmentId, memberId.Value);
                if (suggestions == null)
                    return NotFound();

                return Ok(_mapper.Map<IReadOnlyList<SuggestedStaffResponse>>(suggestions));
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
        // PUT: api/assignments/approve
        [HttpPut("approve")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<IReadOnlyList<AssignmentResponse>>> Approve(
            [FromBody] AssignmentApproveRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            if (request == null || request.AssignmentIds == null || !request.AssignmentIds.Any())
                return BadRequest("Danh sách assignmentId không được để trống.");

            var ids = (IReadOnlyList<long>)request.AssignmentIds;

            try
            {
                var result = await _service.ApproveAssignmentsAsync(ids, memberId.Value);
                if (result == null || result.Count == 0)
                    return NoContent();

                var response = _mapper.Map<IReadOnlyList<AssignmentResponse>>(result);
                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/assignments/reject
        [HttpPut("reject")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<AssignmentResponse>> Reject(
            [FromBody] AssignmentRejectRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            if (request == null)
                return BadRequest("Body yêu cầu không được để trống.");

            if (request.AssignmentId <= 0)
                return BadRequest("AssignmentId không hợp lệ.");

            if (string.IsNullOrWhiteSpace(request.Reason))
                return BadRequest("Lý do reject không được để trống.");

            try
            {
                var result = await _service.RejectAssignmentAsync(
                    request.AssignmentId,
                    request.Reason);

                var response = _mapper.Map<AssignmentResponse>(result);
                return Ok(response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/assignments/busy
        [HttpPut("busy")]
        [Authorize]
        public async Task<ActionResult<AssignmentResponse>> Busy(
            [FromBody] AssignmentBusyRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            if (request == null)
                return BadRequest("Body yêu cầu không được để trống.");

            if (request.AssignmentId <= 0)
                return BadRequest("AssignmentId không hợp lệ.");

            if (string.IsNullOrWhiteSpace(request.Reason))
                return BadRequest("Lý do báo bận không được để trống.");

            try
            {
                var result = await _service.MarkBusyAsync(
                    request.AssignmentId,
                    memberId.Value,
                    request.Reason);

                var response = _mapper.Map<AssignmentResponse>(result);
                return Ok(response);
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

        private long? GetMemberIdFromClaims()
        {
            var memberClaim = User.FindFirst("memberId");
            if (memberClaim == null)
                return null;

            return long.TryParse(memberClaim.Value, out var id) ? id : null;
        }

        // GET: api/assignments/members/5/sessions
        [HttpGet("members/{memberId:long}/sessions")]
        public async Task<ActionResult<PagedResponse<DashboardTeachingHistoryItemResponse>>> GetSessionsByMember(
            long memberId,
            [FromQuery] bool? hasContract,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10)
        {
            var result = await _sessionService
                .GetSessionsForMemberWithContractFilterAsync(memberId, hasContract, pageNumber, pageSize);

            var items = _mapper.Map<IReadOnlyList<DashboardTeachingHistoryItemResponse>>(
                result.Items,
                opt => opt.Items["memberId"] = memberId
            );

            var response = new PagedResponse<DashboardTeachingHistoryItemResponse>
            {
                PageNumber = result.PageNumber,
                PageSize = result.PageSize,
                TotalItems = result.TotalItems,
                TotalPages = result.TotalPages,
                Items = items
            };

            return Ok(response);
        }

    }
}
