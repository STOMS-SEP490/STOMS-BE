using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/topics")]
    public class TopicController : ControllerBase
    {
        private readonly ITopicService _service;
        private readonly IMapper _mapper;

        public TopicController(
            ITopicService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/topics/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<TopicResponse>>> GetFilter([FromQuery] TopicFilterRequest request)
        {
            var filter = _mapper.Map<TopicBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<TopicResponse>>(paged));
        }

        // GET: api/topics/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<TopicResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<TopicResponse>(item));
        }

        // POST: api/topics
        [HttpPost]
        public async Task<ActionResult<TopicResponse>> Create(TopicCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<TopicBM>(request));

            var response = _mapper.Map<TopicResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.TopicId },
                response);
        }

        // PUT: api/topics/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<TopicResponse>> Update(
            long id,
            TopicUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<TopicBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<TopicResponse>(updated));
        }

        // PUT: api/topics/5/activate
        [HttpPut("{id:long}/activate")]
        public async Task<ActionResult<TopicResponse>> Activate(long id)
        {
            var updated = await _service.ActivateAsync(id);
            if (updated == null)
                return NotFound();
            return Ok(_mapper.Map<TopicResponse>(updated));
        }

        // PUT: api/topics/5/deactivate
        [HttpPut("{id:long}/deactivate")]
        public async Task<ActionResult<TopicResponse>> Deactivate(long id)
        {
            var updated = await _service.DeactivateAsync(id);
            if (updated == null)
                return NotFound();
            return Ok(_mapper.Map<TopicResponse>(updated));
        }

        // DELETE: api/topics/5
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
