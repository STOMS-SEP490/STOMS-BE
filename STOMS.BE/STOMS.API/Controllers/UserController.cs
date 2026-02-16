using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/users")]
    public class UserController : ControllerBase
    {
        private readonly IUserService _service;
        private readonly IMapper _mapper;

        public UserController(
            IUserService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/users/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<UserResponse>>> GetFilter([FromQuery] UserFilterRequest request)
        {
            var filter = _mapper.Map<UserBM>(request);
            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize); 

            return Ok(_mapper.Map<PagedResponse<UserResponse>>(paged));
        }

        // GET: api/users/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<UserResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<UserResponse>(item));
        }

        // POST: api/users
        [HttpPost]
        public async Task<ActionResult<UserResponse>> Create(UserCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<UserBM>(request));

            var response = _mapper.Map<UserResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.UserId },
                response);
        }

        // PUT: api/users/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<UserResponse>> Update(
            long id,
            UserUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<UserBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<UserResponse>(updated));
        }

        // DELETE: api/users/5
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var ok = await _service.DeleteAsync(id);

            if (!ok)
                return NotFound();

            return NoContent();
        }
    }
}
