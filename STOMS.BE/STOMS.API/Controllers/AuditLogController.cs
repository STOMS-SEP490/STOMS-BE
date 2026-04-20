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
    [Route("api/audit-logs")]
    public class AuditLogController : ControllerBase
    {
        private readonly IAuditLogService _service;
        private readonly IMapper _mapper;

        public AuditLogController(
            IAuditLogService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/auditlogs/filter
        [HttpGet("filter")]
        [Authorize(Roles ="1")]
        public async Task<ActionResult<PagedResponse<AuditLogResponse>>> GetFilter([FromQuery] AuditLogFilterRequest request)
        {
            var filter = _mapper.Map<AuditLogFilterBM>(request);

            var paged = await _service.GetAuditLogsAsync(filter);

            return Ok(_mapper.Map<PagedResponse<AuditLogResponse>>(paged));
        }
    }
}
