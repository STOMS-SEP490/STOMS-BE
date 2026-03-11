using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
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
}

