using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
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
    public async Task<ActionResult<DashboardUsersOverviewResponse>> GetUsersOverview()
    {
        var data = await _dashboardService.GetUsersOverviewAsync();
        return Ok(_mapper.Map<DashboardUsersOverviewResponse>(data));
    }

    // GET: api/dashboard/users/{memberId}/teaching-history
    [HttpGet("users/{memberId:long}/teaching-history")]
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
    public async Task<ActionResult<DashboardUserWorkloadResponse>> GetUserWorkload(
        long memberId,
        [FromQuery] DashboardUserWorkloadRequest request)
    {
        var data = await _dashboardService.GetUserWorkloadAsync(memberId, request.Range, request.From, request.To);
        return Ok(_mapper.Map<DashboardUserWorkloadResponse>(data));
    }

    // GET: api/dashboard/users/{memberId}/attendance-history
    [HttpGet("users/{memberId:long}/attendance-history")]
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
    public async Task<IActionResult> GetTopicDistribution()
    {
        var result = await _dashboardService.GetTopicDistributionAsync();

        return Ok(result);
    }

    [HttpGet("equipments/statistics")]
    public async Task<IActionResult> GetEquipmentStatistics()
    {
        var result = await _dashboardService.GetEquipmentStatisticsAsync();

        var response = _mapper.Map<DashboardEquipmentStatisticsResponse>(result);

        return Ok(response);
    }

    [HttpGet("equipments/category-distribution")]
    public async Task<IActionResult> GetEquipmentCategoryDistribution()
    {
        var data = await _dashboardService.GetEquipmentCategoryDistributionAsync();

        var response = _mapper.Map<List<DashboardEquipmentCategoryDistributionResponse>>(data);

        return Ok(response);
    }

    [HttpGet("courses/summary")]
    public async Task<IActionResult> GetCourseSummary()
    {
        var data = await _dashboardService.GetCourseSummaryAsync();

        var response = _mapper.Map<DashboardCourseSummaryResponse>(data);

        return Ok(response);
    }

    [HttpGet("subjects/topic-distribution")]
    public async Task<IActionResult> GetSubjectTopicDistribution()
    {
        var data = await _dashboardService.GetSubjectTopicDistributionAsync();

        var response = _mapper.Map<List<DashboardSubjectTopicDistributionResponse>>(data);

        return Ok(response);
    }

    [HttpGet("subjects/session-statistics")]
    public async Task<IActionResult> GetSubjectSessionStatistics()
    {
        var data = await _dashboardService.GetSubjectSessionStatisticsAsync();

        var response = _mapper.Map<DashboardSubjectSessionStatisticsResponse>(data);

        return Ok(response);
    }

    [HttpGet("courses/popular")]
    public async Task<IActionResult> GetPopularCourses()
    {
        var result = await _dashboardService.GetPopularCoursesAsync();

        var response = _mapper.Map<List<DashboardPopularCourseResponse>>(result);

        return Ok(response);
    }
}

