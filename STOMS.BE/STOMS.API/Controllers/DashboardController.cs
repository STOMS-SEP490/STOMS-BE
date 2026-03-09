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
    [HttpGet("users")]
    public async Task<ActionResult<DashboardUsersSummaryResponse>> GetUsersSummary()
    {
        var data = await _dashboardService.GetUsersSummaryAsync();
        return Ok(_mapper.Map<DashboardUsersSummaryResponse>(data));
    }
}

