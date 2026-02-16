using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/roles")]
    public class RoleController : ControllerBase
    {
        private readonly IRoleService _service;
        private readonly IMapper _mapper;

        public RoleController(
            IRoleService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/roles/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<RoleResponse>>> GetFilter([FromQuery] RoleFilterRequest request)
        {
            var filter = _mapper.Map<RoleBM>(request);

            // Note: RoleFilterRequest doesn't have PageNumber/PageSize, using defaults
            var paged = await _service.GetPagedFilteredAsync(
                filter,
                1, // Default page number
                10); // Default page size

            return Ok(_mapper.Map<PagedResponse<RoleResponse>>(paged));
        }

        // GET: api/roles/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<RoleResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<RoleResponse>(item));
        }

        // Note: Role doesn't have Create/Update requests defined
        // If needed, add RoleCreateRequest and RoleUpdateRequest to RoleRequest.cs
    }
}
