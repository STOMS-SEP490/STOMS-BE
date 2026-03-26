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
    [Route("api/equipment")]
    public class EquipmentController : ControllerBase
    {
        private readonly IEquipmentService _service;
        private readonly IMapper _mapper;

        public EquipmentController(
            IEquipmentService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/equipment/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<EquipmentResponse>>> GetFilter([FromQuery] EquipmentFilterRequest request)
        {
            var filter = _mapper.Map<EquipmentBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<EquipmentResponse>>(paged));
        }

        // GET: api/equipment/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<EquipmentResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<EquipmentResponse>(item));
        }

        // POST: api/equipment
        [HttpPost]
        [Authorize(Roles = "6")]
        public async Task<ActionResult<EquipmentResponse>> Create([FromForm] EquipmentCreateRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            if (request == null)
                return BadRequest("Body yêu cầu không được để trống.");

            try
            {
                await using var stream = request.Img?.OpenReadStream();
                await using var handoverMinuteStream = request.HandoverMinuteImg?.OpenReadStream();
                var created = await _service.CreateAsync(
                    _mapper.Map<EquipmentBM>(request),
                    userId.Value,
                    stream,
                    request.Img?.FileName,
                    request.Img?.ContentType,
                    request.Img?.Length,
                    handoverMinuteStream,
                    request.HandoverMinuteImg?.FileName,
                    request.HandoverMinuteImg?.ContentType,
                    request.HandoverMinuteImg?.Length);

                var response = _mapper.Map<EquipmentResponse>(created);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = response.EquipmentId },
                    response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/equipments/5
        [HttpPut("{id:long}/info")]
        [Authorize(Roles = "6")]
        public async Task<ActionResult<EquipmentResponse>> UpdateInfo(
            long id,
            [FromForm] EquipmentInfoUpdateRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            if (request == null)
                return BadRequest("Body yêu cầu không được để trống.");

            try
            {
                await using var stream = request.Img?.OpenReadStream();
                await using var handoverMinuteStream = request.HandoverMinuteImg?.OpenReadStream();
                var updated = await _service.UpdateAsync(
                    id,
                    _mapper.Map<EquipmentBM>(request),
                    userId.Value,
                    stream,
                    request.Img?.FileName,
                    request.Img?.ContentType,
                    request.Img?.Length,
                    handoverMinuteStream,
                    request.HandoverMinuteImg?.FileName,
                    request.HandoverMinuteImg?.ContentType,
                    request.HandoverMinuteImg?.Length);

                if (updated == null)
                    return NotFound();

                return Ok(_mapper.Map<EquipmentResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/equipments/5/status
        [HttpPut("{id:long}/status")]
        [Authorize(Roles = "6")]
        public async Task<ActionResult<EquipmentResponse>> UpdateStatus(
            long id,
            EquipmentStatusUpdateRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            var updated = await _service.UpdateStatusAsync(id, request.Status, userId.Value);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<EquipmentResponse>(updated));
        }

        // DELETE: api/equipment/5
        //[HttpDelete("{id:long}")]
        //public async Task<IActionResult> Delete(long id)
        //{
        //    var ok = await _service.DeleteAsync(id);

        //    if (!ok)
        //        return NotFound();

        //    return NoContent();
        //}
        private long? GetUserIdFromClaims()
        {
            var userClaim = User.FindFirst("userId");
            if (userClaim == null)
                return null;

            return long.TryParse(userClaim.Value, out var id) ? id : null;
        }
    }
}
