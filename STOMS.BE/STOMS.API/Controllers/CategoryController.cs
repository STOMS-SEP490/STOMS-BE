using AutoMapper;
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
        public async Task<ActionResult<CategoryResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<CategoryResponse>(item));
        }

        // POST: api/categories
        [HttpPost]
        public async Task<ActionResult<CategoryResponse>> Create(CategoryCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<CategoryBM>(request));

            var response = _mapper.Map<CategoryResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.CategoryId },
                response);
        }

        // PUT: api/categories/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<CategoryResponse>> Update(
            long id,
            CategoryUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<CategoryBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<CategoryResponse>(updated));
        }

        // DELETE: api/categories/5
        //[HttpDelete("{id:long}")]
        //public async Task<IActionResult> Delete(long id)
        //{
        //    var ok = await _service.DeleteAsync(id);

        //    if (!ok)
        //        return NotFound();

        //    return NoContent();
        //}
    }
}
