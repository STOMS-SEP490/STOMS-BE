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

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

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

        // POST: api/roles
        [HttpPost]
        public async Task<ActionResult<RoleResponse>> Create(RoleCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<RoleBM>(request));

            var response = _mapper.Map<RoleResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.RoleId },
                response);
        }

        // PUT: api/roles/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<RoleResponse>> Update(
            long id,
            RoleUpdateRequest request)
        {
            if (await _service.HasAnyUserAsync(id))
            {
                return BadRequest("Không thể sửa Vai Trò này vì đang có người dùng sử dụng.");
            }

            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<RoleBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<RoleResponse>(updated));
        }

        // DELETE: api/roles/5
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            if (await _service.HasAnyUserAsync(id))
            {
                return BadRequest("Không thể xóa Vai Trò này vì đang có người dùng sử dụng.");
            }

            var ok = await _service.DeleteAsync(id);

            if (!ok)
                return NotFound();

            return NoContent();
        }
    }
}
