using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Repository.Models;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IMapper _mapper;

    public DashboardController(IDashboardService dashboardService, IMapper mapper)
    {
        _dashboardService = dashboardService;
        _mapper = mapper;
    }

    // GET: api/dashboard/users
    // Trả về cả tổng quan + phân bố theo vai trò trong 1 API
    [HttpGet("users/statistics")]
    [Authorize]
    public async Task<ActionResult<DashboardUsersOverviewResponse>> GetUsersOverview()
    {
        var data = await _dashboardService.GetUsersOverviewAsync();
        return Ok(_mapper.Map<DashboardUsersOverviewResponse>(data));
    }

    // GET: api/dashboard/users/{memberId}/teaching-history
    [HttpGet("users/{memberId:long}/teaching-history")]
    [Authorize]

    public async Task<ActionResult<PagedResponse<DashboardTeachingHistoryItemResponse>>> GetUserTeachingHistory(
        long memberId,
        [FromQuery] DashboardTeachingHistoryFilterRequest request)
    {
        var paged = await _dashboardService.GetUserTeachingHistoryAsync(
            memberId,
            request.Keyword,
            request.From,
            request.ToExclusive,
            request.SessionStatus,
            request.StaffRole,
            request.IsOnline,
            request.PageNumber,
            request.PageSize);

        return Ok(_mapper.Map<PagedResponse<DashboardTeachingHistoryItemResponse>>(paged));
    }

    // GET: api/dashboard/users/{memberId}/workload
    [HttpGet("users/{memberId:long}/workload")]
    [Authorize]

    public async Task<ActionResult<DashboardUserWorkloadResponse>> GetUserWorkload(
        long memberId,
        [FromQuery] DashboardUserWorkloadRequest request)
    {
        var data = await _dashboardService.GetUserWorkloadAsync(memberId, request.Range, request.From, request.To);
        return Ok(_mapper.Map<DashboardUserWorkloadResponse>(data));
    }

    // GET: api/dashboard/users/{memberId}/attendance-history
    [HttpGet("users/{memberId:long}/attendance-history")]
    [Authorize]

    public async Task<ActionResult<PagedResponse<DashboardAttendanceHistoryItemResponse>>> GetUserAttendanceHistory(
        long memberId,
        [FromQuery] DashboardAttendanceHistoryFilterRequest request)
    {
        var paged = await _dashboardService.GetUserAttendanceHistoryAsync(
            memberId,
            request.Keyword,
            request.From,
            request.ToExclusive,
            request.MissingCheckin,
            request.MissingCheckout,
            request.PageNumber,
            request.PageSize);

        return Ok(_mapper.Map<PagedResponse<DashboardAttendanceHistoryItemResponse>>(paged));
    }

    // GET: api/dashboard/teams/statistics
    [HttpGet("teams/statistics")]
    [Authorize]

    public async Task<ActionResult<PagedResponse<DashboardTeamStatisticsResponse>>> GetTeamStatistics(
        [FromQuery] DashboardTeamStatisticsRequest request)
    {
        var data = await _dashboardService.GetTeamStatisticsAsync(
            request.TeamId,
            request.Keyword,
            request.From,
            request.ToExclusive,
            request.PageNumber,
            request.PageSize);

        return Ok(_mapper.Map<PagedResponse<DashboardTeamStatisticsResponse>>(data));
    }

    [HttpGet("team-topics/distribution")]
    [Authorize]

    public async Task<IActionResult> GetTopicDistribution()
    {
        var result = await _dashboardService.GetTopicDistributionAsync();

        return Ok(result);
    }

    [HttpGet("equipments/statistics")]
    [Authorize]

    public async Task<IActionResult> GetEquipmentStatistics()
    {
        var result = await _dashboardService.GetEquipmentStatisticsAsync();

        var response = _mapper.Map<DashboardEquipmentStatisticsResponse>(result);

        return Ok(response);
    }

    [HttpGet("equipments/category-distribution")]
    [Authorize]

    public async Task<IActionResult> GetEquipmentCategoryDistribution()
    {
        var data = await _dashboardService.GetEquipmentCategoryDistributionAsync();

        var response = _mapper.Map<List<DashboardEquipmentCategoryDistributionResponse>>(data);

        return Ok(response);
    }

    [HttpGet("courses/summary")]
    [Authorize]

    public async Task<IActionResult> GetCourseSummary()
    {
        var data = await _dashboardService.GetCourseSummaryAsync();

        var response = _mapper.Map<DashboardCourseSummaryResponse>(data);

        return Ok(response);
    }

    [HttpGet("subjects/topic-distribution")]
    [Authorize]

    public async Task<IActionResult> GetSubjectTopicDistribution()
    {
        var data = await _dashboardService.GetSubjectTopicDistributionAsync();

        var response = _mapper.Map<List<DashboardSubjectTopicDistributionResponse>>(data);

        return Ok(response);
    }

    [HttpGet("subjects/session-statistics")]
    [Authorize]

    public async Task<IActionResult> GetSubjectSessionStatistics()
    {
        var data = await _dashboardService.GetSubjectSessionStatisticsAsync();

        var response = _mapper.Map<DashboardSubjectSessionStatisticsResponse>(data);

        return Ok(response);
    }

    [HttpGet("courses/popular")]
    [Authorize]

    public async Task<IActionResult> GetPopularCourses()
    {
        var result = await _dashboardService.GetPopularCoursesAsync();

        var response = _mapper.Map<List<DashboardPopularCourseResponse>>(result);

        return Ok(response);
    }

    [HttpGet("events/summary")]
    [Authorize]

    public async Task<IActionResult> GetEventSummary()
    {
        var result = await _dashboardService.GetEventSummaryAsync();

        var response = _mapper.Map<DashboardEventSummaryResponse>(result);

        return Ok(response);
    }

    [HttpGet("events/status-distribution")]
    [Authorize]

    public async Task<IActionResult> GetEventStatusDistribution()
    {
        var result = await _dashboardService.GetEventStatusDistributionAsync();

        var response = _mapper.Map<List<DashboardEventStatusDistributionResponse>>(result);

        return Ok(response);
    }

    [HttpGet("events/session-statistics")]
    [Authorize]

    public async Task<IActionResult> GetEventSessionStatistics()
    {
        var result = await _dashboardService
            .GetEventSessionStatisticsAsync();

        var response = _mapper.Map<DashboardEventSessionStatisticsResponse>(result);

        return Ok(response);
    }

    [HttpGet("events/upcoming")]
    [Authorize]

    public async Task<ActionResult<PagedResponse<DashboardUpcomingEventResponse>>> GetUpcomingEvents(
    [FromQuery] string? keyword,
    [FromQuery] DateOnly? fromDate,
    [FromQuery] DateOnly? toDate,
    [FromQuery] int pageNumber = 1,
    [FromQuery] int pageSize = 10)
    {
        var result = await _dashboardService.GetUpcomingEventsAsync(
            keyword,
            fromDate,
            toDate,
            pageNumber,
            pageSize);
        return Ok(_mapper.Map<PagedResponse<DashboardUpcomingEventResponse>>(result));
    }

    [HttpGet("contracts/summary")]
    [Authorize]

    public async Task<IActionResult> GetContractSummary()
    {
        var result = await _dashboardService.GetContractSummaryAsync();

        var response = _mapper.Map<DashboardContractSummaryResponse>(result);

        return Ok(response);
    }

    [HttpGet("contracts/value-statistics")]
    [Authorize]

    public async Task<IActionResult> GetContractValueStatistics()
    {
        var result = await _dashboardService.GetContractValueStatisticsAsync();

        var response = _mapper.Map<DashboardContractValueStatisticsResponse>(result);

        return Ok(response);
    }

    [HttpGet("members/{memberId:long}/contracts-statistics")]
    [Authorize]

    public async Task<IActionResult> GetMemberContracts(long memberId,
    [FromQuery] DashboardMemberContractSummaryRequest request)
    {
        var bm = _mapper.Map<DashboardMemberContractBM>(request);

        var result = await _dashboardService
            .GetMemberContractsAsync(memberId,bm);

        var response = _mapper.Map<DashboardMemberContractSummaryResponse>(result);

        return Ok(response);
    }

    [HttpGet("skills/statistics")]
    [Authorize]

    public async Task<IActionResult> GetSkillStatistics()
    {
        var result = await _dashboardService.GetSkillStatisticsAsync();

        var response = _mapper.Map<DashboardSkillStatisticsResponse>(result);

        return Ok(response);
    }

    [HttpGet("wallet/summary")]
    [Authorize]

    public async Task<IActionResult> GetWalletSummary([FromQuery] DashboardWalletRequest request)
    {
        var result = await _dashboardService.GetWalletSummaryAsync(_mapper.Map<DashboardWalletBMRequest>(request));

        var response = _mapper.Map<List<DashboardWalletSummaryResponse>>(result);

        return Ok(response);
    }

    [HttpGet("wallet/metrics")]
    [Authorize]

    public async Task<IActionResult> GetWalletMetrics([FromQuery] DashboardWalletRequest request)
    {
        var result = await _dashboardService
            .GetWalletMetricsAsync(_mapper.Map<DashboardWalletBMRequest>(request));

        var response = _mapper.Map<List<DashboardWalletMetricsResponse>>(result);
        return Ok(response);
    }

    [HttpGet("wallet/top-contributors")]
    [Authorize]

    public async Task<IActionResult> GetWalletTopContributors([FromQuery] DashboardWalletTopContributorsRequest request)
    {
        var bm = _mapper.Map<DashboardWalletTopContributorsBM>(request);

        var result = await _dashboardService.GetWalletTopContributorsAsync(bm);

        var response = _mapper.Map<List<DashboardWalletTopContributorsResponse>>(result);

        return Ok(response);
    }

    [HttpGet("request/summary")]
    [Authorize]

    public async Task<IActionResult> GetRequestSummary([FromQuery] DashboardSessionRequestRequest request)
    {
        var bm = _mapper.Map<DashboardSessionRequestBM>(request);

        var result = await _dashboardService.GetRequestSummaryAsync(bm);

        var response = _mapper.Map<DashboardRequestSummaryResponse>(result);

        return Ok(response);
    }

    [HttpGet("sessions/summary")]
    [Authorize]

    public async Task<IActionResult> GetSessionSummary([FromQuery] DashboardSessionRequestRequest request)
    {
        var bm = _mapper.Map<DashboardSessionRequestBM>(request);

        var result = await _dashboardService.GetSessionSummaryAsync(bm);

        var response = _mapper.Map<DashboardSessionSummaryResponse>(result);

        return Ok(response);
    }

    [HttpPost("export")]
    [Authorize(Roles ="1")]
    public async Task<IActionResult> ExportDashboard([FromBody] DashboardExportRequest request)
    {
        var memberId = GetMemberIdFromClaims();
        if (memberId == null)
            return Unauthorized();
        var fileBytes = await _dashboardService.ExportDashboardAsync(
            memberId.Value,
            request.StartAt,
            request.EndAt,
            request.SheetTypes);

        return File(
            fileBytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "STOMS_Reports.xlsx");
    }
    private long? GetMemberIdFromClaims()
    {
        var memberClaim = User.FindFirst("memberId");
        if (memberClaim == null)
            return null;

        return long.TryParse(memberClaim.Value, out var id) ? id : null;
    }
}

