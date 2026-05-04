using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;
using System.Linq;
using System.Threading.Tasks;
using static Google.Apis.Requests.BatchRequest;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/sessions")]
    public class SessionController : ControllerBase
    {
        private readonly ISessionService _sessionService;
        private readonly IMemberService _memberService;
        private readonly IMapper _mapper;

        public SessionController(
            ISessionService sessionService,
            IMemberService memberService,
            IMapper mapper)
        {
            _sessionService = sessionService;
            _memberService  = memberService;
            _mapper = mapper;
        }

        // GET: api/sessions/filter
        // Hỗ trợ filter tổng hợp:
        //   - Statuses  : nhiều status, truyền số hoặc tên  (ví dụ: ?Statuses=1&Statuses=Approved)
        //   - TeamId    : sessions thuộc team (qua TeamSessions)
        //   - MemberId  : sessions có assignment của member (qua Assignments)
        // Role-based auto-scoping (dựa trên activeRoleId trong token):
        //   - Teacher/TA    : MemberId luôn lấy từ token
        //   - TeamLeader    : TeamId lấy từ team của member trong token
        [HttpGet("filter")]
        [Authorize]
        public async Task<ActionResult<PagedResponse<SessionResponse>>> GetFilter([FromQuery] SessionFilterRequest request)
        {
            var filter = _mapper.Map<SessionBM>(request);

            // Parse Statuses: hỗ trợ số ("1") hoặc tên ("Pending")
            filter.FilterStatuses = ParseStatuses(request.Statuses);
            filter.FilterTeamId   = request.TeamId;
            filter.FilterMemberId = request.MemberId;
            filter.FilterProgramCoordinatorId = request.ProgramCoordinatorId;
            filter.FilterHasContract = request.HasContract;

            // ===== Role-based auto-assignment =====
            var roleId   = GetRoleIdFromClaims();
            var memberId = GetMemberIdFromClaims();

            if (request.HasContract.HasValue)
            {
                if (!memberId.HasValue)
                    return Unauthorized("Không tìm thấy memberId trong token.");

                // Lọc session của chính member trong token và check contract theo member đó
                filter.FilterMemberId = memberId.Value;
                filter.FilterContractMemberId = memberId.Value;
            }

            if (roleId.HasValue && memberId.HasValue)
            {
                // Teacher/TA: buộc MemberId theo token — chỉ xem session của chính mình
                if (roleId.Value == (long)StaffRole.Teacher || roleId.Value == (long)StaffRole.Ta)
                {
                    filter.FilterMemberId = memberId.Value;
                }
                // Team Leader: buộc TeamId theo team của member
                else if (roleId.Value == (long)StaffRole.TeamLeader)
                {
                    var member = await _memberService.GetByIdAsync(memberId.Value);
                    if (member == null)
                        return Unauthorized("Không tìm thấy thông tin member từ token.");
                    filter.FilterTeamId = member.TeamId;
                }
            }

            var paged = await _sessionService.GetPagedFilteredWithExtrasAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<SessionResponse>>(paged));
        }


        [HttpGet("{sessionId:long}/team-suggestions")]
        [Authorize(Roles ="1")]
        public async Task<ActionResult<IReadOnlyList<SuitableTeamSuggestionResponse>>> GetTeamSuggestions(long sessionId)
        {
            var suggestions = await _sessionService.SuggestSuitableTeamsAsync(sessionId);
            if (suggestions == null)
                return Ok(new List<SuitableTeamSuggestionResponse>());

            var response = suggestions.Select(s => _mapper.Map<SuitableTeamSuggestionResponse>(s)).ToList();
            return Ok(response);
        }


        // GET: api/sessions/{id}
        // Trả đầy đủ thông tin session kèm Assignments → StaffMember → User/Skills,
        // Attendances, Contracts → CreatedByMember, TaskReports, TeamSessions → Team
        [HttpGet("{id:long}")]
        [Authorize]
        public async Task<ActionResult<SessionResponse>> GetById(long id)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            var roleId = GetRoleIdFromClaims();
            var item = await _sessionService.GetDetailsByIdAsync(id, memberId.Value, roleId);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<SessionResponse>(item));
        }

        // POST: api/sessions
        //[HttpPost]
        //public async Task<ActionResult<SessionResponse>> Create(SessionCreateRequest request)
        //{
        //    var created = await _sessionService.CreateAsync(
        //        _mapper.Map<SessionBM>(request));

        //    var response = _mapper.Map<SessionResponse>(created);

        //    return CreatedAtAction(
        //        nameof(GetById),
        //        new { id = response.SessionId },
        //        response);
        //}

        // PUT: api/sessions/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<SessionResponse>> Update(
            long id,
            SessionUpdateRequest request)
        {
            var updated = await _sessionService.UpdateAsync(
                id,
                _mapper.Map<SessionBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<SessionResponse>(updated));
        }

        // DELETE: api/sessions/5
        //[HttpDelete("{id:long}")]
        //public async Task<IActionResult> Delete(long id)
        //{
        //    var ok = await _sessionService.DeleteAsync(id);

        //    if (!ok)
        //        return NotFound();

        //    return NoContent();
        //}

        [HttpPut("cancel")]
        [Authorize(Roles = "1,3")]
        public async Task<IActionResult> CancelSessions([FromBody] CancelSessionsRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            var bm = _mapper.Map<CancelSessionsBM>(request);

            await _sessionService.CancelSessionsAsync(bm,memberId.Value);

            return NoContent();
        }
        /// <summary>
        /// Parse danh sách status từ string, hỗ trợ số ("1","2") hoặc tên enum ("Pending","Approved").
        /// </summary>
        private static IReadOnlyList<SessionStatus> ParseStatuses(List<string>? raw)
        {
            if (raw == null || raw.Count == 0)
                return Array.Empty<SessionStatus>();

            var result = new List<SessionStatus>();
            foreach (var s in raw)
            {
                if (short.TryParse(s, out var num) && Enum.IsDefined(typeof(SessionStatus), num))
                    result.Add((SessionStatus)num);
                else if (Enum.TryParse<SessionStatus>(s, ignoreCase: true, out var named))
                    result.Add(named);
                // giá trị không hợp lệ thì bỏ qua
            }
            return result;
        }

        private long? GetRoleIdFromClaims()
        {
            var claim = User.FindFirst("roleId");
            if (claim == null) return null;
            return long.TryParse(claim.Value, out var id) ? id : null;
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
