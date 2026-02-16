using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/attachments")]
    public class AttachmentController : ControllerBase
    {
        private readonly IAttachmentService _service;
        private readonly IMapper _mapper;

        public AttachmentController(
            IAttachmentService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/attachments/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<AttachmentResponse>>> GetFilter([FromQuery] AttachmentFilterRequest request)
        {
            var filter = _mapper.Map<AttachmentBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<AttachmentResponse>>(paged));
        }

        // GET: api/attachments/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<AttachmentResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<AttachmentResponse>(item));
        }

        // POST: api/attachments
        [HttpPost]
        public async Task<ActionResult<AttachmentResponse>> Create(AttachmentCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<AttachmentBM>(request));

            var response = _mapper.Map<AttachmentResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.AttachmentId },
                response);
        }

        // PUT: api/attachments/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<AttachmentResponse>> Update(
            long id,
            AttachmentUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<AttachmentBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<AttachmentResponse>(updated));
        }

        // DELETE: api/attachments/5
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
