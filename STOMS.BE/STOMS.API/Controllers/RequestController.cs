using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/requests")]
    public class RequestController : ControllerBase
    {
        private readonly IRequestService _service;
        private readonly IMapper _mapper;

        public RequestController(
            IRequestService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/requests/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<RequestResponse>>> GetFilter([FromQuery] RequestFilterRequest request)
        {
            var filter = _mapper.Map<RequestBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<RequestResponse>>(paged));
        }

        // GET: api/requests/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<RequestResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<RequestResponse>(item));
        }

        // POST: api/requests
        [HttpPost]
        public async Task<ActionResult<RequestResponse>> Create(RequestCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<RequestBM>(request));

            var response = _mapper.Map<RequestResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.RequestId },
                response);
        }

        // PUT: api/requests/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<RequestResponse>> Update(
            long id,
            RequestUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<RequestBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<RequestResponse>(updated));
        }

        // DELETE: api/requests/5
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
