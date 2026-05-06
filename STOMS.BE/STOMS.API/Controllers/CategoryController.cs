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
    [Route("api/categories")]
    public class CategoryController : ControllerBase
    {
        private readonly ICategoryService _service;
        private readonly IMapper _mapper;

        public CategoryController(
            ICategoryService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/categories/filter
        [HttpGet("filter")]
        [Authorize]
        public async Task<ActionResult<PagedResponse<CategoryResponse>>> GetFilter([FromQuery] CategoryFilterRequest request)
        {
            var filter = _mapper.Map<CategoryBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<CategoryFilterResponse>>(paged));
        }

        // GET: api/categories/1
        [HttpGet("{id:long}")]
        [Authorize]
        public async Task<ActionResult<CategoryResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<CategoryResponse>(item));
        }

        // POST: api/categories
        [HttpPost]
        [Authorize(Roles = "6")]

        public async Task<ActionResult<CategoryResponse>> Create([FromBody] CategoryCreateRequest? request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();

            if (request == null)
                return BadRequest(new { message = "Request không hợp lệ" });
            var created = await _service.CreateAsync(   
                _mapper.Map<CategoryBM>(request), userId.Value);

            var response = _mapper.Map<CategoryResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.CategoryId },
                response);
        }

        // PUT: api/categories/5
        [HttpPut("{id:long}")]
        [Authorize(Roles = "6")]

        public async Task<ActionResult<CategoryResponse>> Update(
            long id,
            [FromBody] CategoryUpdateRequest? request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();

            if (request == null)
                return BadRequest(new { message = "Request không hợp lệ" });
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<CategoryBM>(request), userId.Value);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<CategoryResponse>(updated));
        }

        // DELETE: api/categories/5
        [HttpDelete("{id:long}")]
        [Authorize(Roles = "6")]
        public async Task<IActionResult> Delete(long id)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            var ok = await _service.DeleteAsync(id,userId.Value);

            if (!ok)
                return NotFound();

            return NoContent();
        }

        private long? GetUserIdFromClaims()
        {
            var userClaim = User.FindFirst("userId");
            if (userClaim == null)
                return null;

            return long.TryParse(userClaim.Value, out var id) ? id : null;
        }

    }
}
