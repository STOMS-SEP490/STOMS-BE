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
    [Route("api/reservations")]
    public class ReservationController : ControllerBase
    {
        private readonly IReservationService _service;
        private readonly IMapper _mapper;

        public ReservationController(
            IReservationService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/reservations/filter
        [HttpGet("filter")]
        [Authorize(Roles = "1,6")]

        public async Task<ActionResult<PagedResponse<ReservationResponse>>> GetFilter([FromQuery] ReservationFilterRequest request)
        {
            var filter = _mapper.Map<ReservationBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<ReservationResponse>>(paged));
        }

        // GET: api/reservations/1
        [HttpGet("{id:long}")]
        [Authorize(Roles = "1,6")]

        public async Task<ActionResult<ReservationResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<ReservationResponse>(item));
        }

        // GET: api/reservations/availability
        [HttpGet("availability")]
        [Authorize(Roles = "1,6")]

        public async Task<ActionResult<PagedResponse<EquipmentResponse>>>
        GetAvailability([FromQuery] CheckAvailabilityRequest request)
        {
            var filter = _mapper.Map<CheckAvailabilityBM>(request);

            var paged = await _service.GetPagedAvailabilityAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<EquipmentResponse>>(paged));
        }

        // POST: api/reservations
        [HttpPost]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<ReservationResponse>> Create(ReservationCreateRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            var created = await _service.CreateAsync(
                _mapper.Map<ReservationBM>(request), userId.Value);

            var response = _mapper.Map<ReservationResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.ReservationId },
                response);
        }

        // PUT: api/reservations/5
        [HttpPut("{id:long}")]
        [Authorize(Roles = "1")]
        public async Task<ActionResult<ReservationResponse>> Update(
            long id,
            ReservationUpdateRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<ReservationBM>(request),userId.Value);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<ReservationResponse>(updated));
        }

        // PUT: api/reservations/cancel-equipment
        //[HttpPut("cancel-equipment")]
        //[Authorize(Roles = "1")]
        //public async Task<ActionResult<ReservationResponse>> CancelEquipment(ReservationStatusRequest request)
        //{
        //    if (request.EquipmentId == null || !request.EquipmentId.Any())
        //        return BadRequest("Phải có ít nhất 1 thiết bị");

        //    var result = await _service.CancelEquipmentReservationsAsync(
        //        request.ReservationId,
        //        request.EquipmentId);

        //    return Ok(_mapper.Map<ReservationResponse>(result));
        //}

        // PUT: api/reservations/uncancel-equipment
        //[HttpPut("uncancel-equipment")]
        //[Authorize(Roles = "1")]
        //public async Task<ActionResult<ReservationResponse>> UncancelEquipment(ReservationStatusRequest request)
        //{
        //    if (request.EquipmentId == null || !request.EquipmentId.Any())
        //        return BadRequest("Phải có ít nhất 1 thiết bị");

        //    var result = await _service.UncancelEquipmentReservationsAsync(
        //        request.ReservationId,
        //        request.EquipmentId);

        //    return Ok(_mapper.Map<ReservationResponse>(result));
        //}

        // DELETE: api/reservations/5
        [HttpDelete("{id:long}")]
        [Authorize(Roles = "1")]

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
