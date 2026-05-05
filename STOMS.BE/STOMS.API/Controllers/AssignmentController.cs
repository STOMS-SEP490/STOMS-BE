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
        //[HttpPost]
        //public async Task<ActionResult<AssignmentResponse>> Create(AssignmentCreateRequest request)
        //{
        //    var created = await _service.CreateAsync(
        //        _mapper.Map<AssignmentBM>(request));

        //    var response = _mapper.Map<AssignmentResponse>(created);

        //    return CreatedAtAction(
        //        nameof(GetById),
        //        new { id = response.AssignmentId },
        //        response);
        //}

        // PUT: api/assignments/5
        //[HttpPut("{id:long}")]
        //public async Task<ActionResult<AssignmentResponse>> Update(
        //    long id,
        //    AssignmentUpdateRequest request)
        //{
        //    var updated = await _service.UpdateAsync(
        //        id,
        //        _mapper.Map<AssignmentBM>(request));

        //    if (updated == null)
        //        return NotFound();

        //    return Ok(_mapper.Map<AssignmentResponse>(updated));
        //}

        // DELETE: api/assignments/5
        //[HttpDelete("{id:long}")]
        //public async Task<IActionResult> Delete(long id)
        //{
        //    var ok = await _service.DeleteAsync(id);

        //    if (!ok)
        //        return NotFound();

        //    return NoContent();
        //}

        // PUT: api/assignments/assign-members
        [HttpPut("assign-members")]
        [Authorize(Roles = "1,2")]
        public async Task<ActionResult<List<AssignmentResponse>>> AssignMembers(
            [FromBody] AssignMembersRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            
            var roleId = GetRoleIdFromClaims();
            var isManager = roleId == 1;
            
            try
            {
                var items = _mapper.Map<IReadOnlyList<AssignMemberItemBM>>(request.Items);
                var result = await _service.AssignMembersAsync(items, memberId.Value);
                
                // Nếu là Manager (roleId = 1) thì tự động approve luôn
                if (isManager && result.Any())
                {
                    var assignmentIds = result.Select(a => a.AssignmentId).ToList();
                    result = await _service.ApproveAssignmentsAsync(assignmentIds, memberId.Value);
                }
                
                return Ok(_mapper.Map<List<AssignmentResponse>>(result));
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new
                {
                    message = ex.Message
                });
            }
        }

        // GET: api/assignments/5/suggest-staff
        [HttpGet("{assignmentId:long}/suggest-staff")]
        [Authorize(Roles = "1,2")]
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
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message });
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

            var ids = (IReadOnlyList<long>)request.AssignmentIds;


            var result = await _service.ApproveAssignmentsAsync(ids, memberId.Value);
            if (result == null || result.Count == 0)
                return NoContent();

            var response = _mapper.Map<IReadOnlyList<AssignmentResponse>>(result);
            return Ok(response);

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


            var result = await _service.RejectAssignmentAsync(
                request.AssignmentId,
                request.Reason, memberId.Value);

            var response = _mapper.Map<AssignmentResponse>(result);
            return Ok(response);

        }

        // PUT: api/assignments/busy
        // Cho phép TeamLeader (2), Teacher (4), TA (5) đánh dấu bận.
        // roleId trong token là activeRoleId nên check đúng tư cách đang đăng nhập.
        [HttpPut("busy")]
        [Authorize(Roles = "2,4,5")]
        public async Task<ActionResult<AssignmentResponse>> Busy(
            [FromBody] AssignmentBusyRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            try
            {
                var result = await _service.MarkBusyAsync(
                    request.AssignmentId,
                    memberId.Value,
                    request.Reason);

                var response = _mapper.Map<AssignmentResponse>(result);
                return Ok(response);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message });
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
