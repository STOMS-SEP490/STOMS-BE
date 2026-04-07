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

            var paged = await _service.GetPagedFilteredWithIsActiveAsync(
                filter,
                request.IsActive,
                request.PageNumber,
                request.PageSize);

            // Filter API chỉ trả thông tin topic, không trả include lists.
            var items = _mapper.Map<IReadOnlyList<TopicResponse>>(paged.Items);
            foreach (var item in items)
            {
                item.EventSessionTopics = null;
                item.Subjects = null;
                item.TeamTopics = null;
            }

            return Ok(new PagedResponse<TopicResponse>
            {
                PageNumber = paged.PageNumber,
                PageSize = paged.PageSize,
                TotalItems = paged.TotalItems,
                TotalPages = paged.TotalPages,
                Items = items
            });
        }

        // GET: api/topics/1
        [HttpGet("{id:long}")]
        [Authorize]
        public async Task<ActionResult<TopicDetailResponse>> GetById(long id)
        {
            var isManager = User.IsInRole("1");
            var item = await _service.GetDetailAsync(id, isManager);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<TopicDetailResponse>(item));
        }

        // POST: api/topics
        [HttpPost]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<TopicResponse>> Create(TopicCreateRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            var created = await _service.CreateAsync(
                _mapper.Map<TopicBM>(request), userId.Value);

            var response = _mapper.Map<TopicResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.TopicId },
                response);
        }

        // PUT: api/topics/5
        [HttpPut("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<TopicResponse>> Update(
            long id,
            TopicUpdateRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<TopicBM>(request), userId.Value);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<TopicResponse>(updated));
        }

        // PUT: api/topics/5/activate
        [HttpPut("{id:long}/activate")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<TopicResponse>> Activate(long id)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            var updated = await _service.ActivateAsync(id,userId.Value);
            if (updated == null)
                return NotFound();
            return Ok(_mapper.Map<TopicResponse>(updated));
        }

        // PUT: api/topics/5/deactivate
        [HttpPut("{id:long}/deactivate")]
        [Authorize(Roles = "1")]

        public async Task<ActionResult<TopicResponse>> Deactivate(long id)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            var updated = await _service.DeactivateAsync(id, userId.Value);
            if (updated == null)
                return NotFound();
            return Ok(_mapper.Map<TopicResponse>(updated));
        }

        // DELETE: api/topics/5
        [HttpDelete("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<IActionResult> Delete(long id)
        {

            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            var ok = await _service.DeleteAsync(id, userId.Value);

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
