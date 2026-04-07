using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/equipment-reservations")]
    public class EquipmentReservationController : ControllerBase
    {
        private readonly IEquipmentReservationService _service;
        private readonly IMapper _mapper;

        public EquipmentReservationController(
            IEquipmentReservationService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/equipment-reservations/filter
        //[HttpGet("filter")]
        //public async Task<ActionResult<PagedResponse<EquipmentReservationResponse>>> GetFilter([FromQuery] EquipmentReservationFilterRequest request)
        //{
        //    var filter = _mapper.Map<EquipmentReservationBM>(request);

        //    var paged = await _service.GetPagedFilteredAsync(
        //        filter,
        //        request.PageNumber,
        //        request.PageSize);

        //    return Ok(_mapper.Map<PagedResponse<EquipmentReservationResponse>>(paged));
        //}

        // GET: api/equipment-reservations/1
        //[HttpGet("{id:long}")]
        //public async Task<ActionResult<EquipmentReservationResponse>> GetById(long id)
        //{
        //    var item = await _service.GetByIdAsync(id, includeDetails: true);

        //    if (item == null)
        //        return NotFound();

        //    return Ok(_mapper.Map<EquipmentReservationResponse>(item));
        //}

        // POST: api/equipment-reservations
        //[HttpPost]
        //public async Task<ActionResult<EquipmentReservationResponse>> Create(EquipmentReservationCreateRequest request)
        //{
        //    var created = await _service.CreateAsync(
        //        _mapper.Map<EquipmentReservationBM>(request));

        //    var response = _mapper.Map<EquipmentReservationResponse>(created);

        //    return CreatedAtAction(
        //        nameof(GetById),
        //        new { id = response.ReservationId },
        //        response);
        //}

        // DELETE: api/equipment-reservations/5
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
