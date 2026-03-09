using AutoMapper;
using Microsoft.AspNetCore.Mvc;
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
    [HttpGet("users")]
    public async Task<ActionResult<DashboardUsersOverviewResponse>> GetUsersOverview()
    {
        var data = await _dashboardService.GetUsersOverviewAsync();
        return Ok(_mapper.Map<DashboardUsersOverviewResponse>(data));
    }
}

