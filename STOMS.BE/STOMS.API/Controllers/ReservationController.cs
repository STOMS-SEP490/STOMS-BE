using AutoMapper;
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
        public async Task<ActionResult<ReservationResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<ReservationResponse>(item));
        }

        // GET: api/reservations/availability
        [HttpGet("availability")]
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
        public async Task<ActionResult<ReservationResponse>> Create(ReservationCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<ReservationBM>(request));

            var response = _mapper.Map<ReservationResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.ReservationId },
                response);
        }

        // PUT: api/reservations/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<ReservationResponse>> Update(
            long id,
            ReservationUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<ReservationBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<ReservationResponse>(updated));
        }

        // PUT: api/reservations/cancel-equipment
        [HttpPut("cancel-equipment")]
        public async Task<ActionResult<ReservationResponse>> CancelEquipment(ReservationStatusRequest request)
        {
            if (request.EquipmentId == null || !request.EquipmentId.Any())
                return BadRequest("Phải có ít nhất 1 thiết bị");

            var result = await _service.CancelEquipmentReservationsAsync(
                request.ReservationId,
                request.EquipmentId);

            return Ok(_mapper.Map<ReservationResponse>(result));
        }

        // PUT: api/reservations/uncancel-equipment
        [HttpPut("uncancel-equipment")]
        public async Task<ActionResult<ReservationResponse>> UncancelEquipment(ReservationStatusRequest request)
        {
            if (request.EquipmentId == null || !request.EquipmentId.Any())
                return BadRequest("Phải có ít nhất 1 thiết bị");

            var result = await _service.UncancelEquipmentReservationsAsync(
                request.ReservationId,
                request.EquipmentId);

            return Ok(_mapper.Map<ReservationResponse>(result));
        }

        // DELETE: api/reservations/5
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
