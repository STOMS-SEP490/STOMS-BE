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
        [Authorize]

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
        [Authorize]

        public async Task<ActionResult<ReservationResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<ReservationResponse>(item));
        }

        // GET: api/reservations/availability
        [HttpGet("availability")]
        [Authorize]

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
        public async Task<ActionResult<List<ReservationResponse>>> Create([FromBody] ReservationBulkCreateRequest? request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();

            var created = await _service.CreateAsync(
                _mapper.Map<List<ReservationBM>>(request?.Reservations),
                userId.Value
            );

            var response = _mapper.Map<List<ReservationResponse>>(created);

            return Ok(response);
        }

        // PUT: api/reservations/5
        [HttpPut("{id:long}")]
        [Authorize(Roles = "1,6")]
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

        // PUT: api/reservations/equipments/unavailable
        [HttpPut("{reservationId}/equipments/unavailable")]
        [Authorize(Roles = "6")]
        public async Task<ActionResult<ReservationResponse>> CancelEquipment(long reservationId, ReservationStatusRequest request)
        {
            if (request.EquipmentId == null || !request.EquipmentId.Any())
                return BadRequest("Phải có ít nhất một thiết bị");

            var result = await _service.CancelEquipmentReservationsAsync(
                reservationId,
                request.EquipmentId);

            return Ok(_mapper.Map<ReservationResponse>(result));
        }

        // PUT: api/reservations/equipments/available
        [HttpPut("{reservationId}/equipments/available")]
        [Authorize(Roles = "6")]
        public async Task<ActionResult<ReservationResponse>> UncancelEquipment(long reservationId, ReservationStatusRequest request)
        {
            if (request.EquipmentId == null || !request.EquipmentId.Any())
                return BadRequest("Phải có ít nhất một thiết bị");

            var result = await _service.UncancelEquipmentReservationsAsync(
                reservationId,
                request.EquipmentId);

            return Ok(_mapper.Map<ReservationResponse>(result));
        }

        // PUT: api/reservations/{reservationId}/equipments/confirm
        // Equipment Manager confirm equipments in reservation
        [HttpPut("{reservationId}/equipments/confirm")]
        [Authorize(Roles = "6")]
        public async Task<ActionResult<ReservationResponse>> ConfirmEquipments(long reservationId, ReservationStatusRequest request)
        {
            if (request.EquipmentId == null || !request.EquipmentId.Any())
                return BadRequest("Phải có ít nhất một thiết bị");

            var result = await _service.UncancelEquipmentReservationsAsync(reservationId,request.EquipmentId);

            return Ok(_mapper.Map<ReservationResponse>(result));
        }

        // PUT: api/reservations/{reservationId}/equipments/reject
        // Equipment Manager reject equipments in reservation
        [HttpPut("{reservationId}/equipments/reject")]
        [Authorize(Roles = "6")]
        public async Task<ActionResult<ReservationResponse>> RejectEquipments(long reservationId, ReservationStatusRequest request)
        {
            if (request.EquipmentId == null || !request.EquipmentId.Any())
                return BadRequest("Phải có ít nhất một thiết bị");

            var result = await _service.CancelEquipmentReservationsAsync(
                reservationId,
                request.EquipmentId);

            return Ok(_mapper.Map<ReservationResponse>(result));
        }

        // DELETE: api/reservations/5
        [HttpDelete("{id:long}")]
        [Authorize(Roles = "1,6")]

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
