using AutoMapper;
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
        public async Task<ActionResult<EquipmentResponse>> Create(EquipmentCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<EquipmentBM>(request));

            var response = _mapper.Map<EquipmentResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.EquipmentId },
                response);
        }

        // PUT: api/equipments/5
        [HttpPut("{id:long}/info")]
        public async Task<ActionResult<EquipmentResponse>> UpdateInfo(
            long id,
            EquipmentInfoUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<EquipmentBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<EquipmentResponse>(updated));
        }

        // PUT: api/equipments/5/status
        [HttpPut("{id:long}/status")]
        public async Task<ActionResult<EquipmentResponse>> UpdateStatus(
            long id,
            EquipmentStatusUpdateRequest request)
        {
            var updated = await _service.UpdateStatusAsync(id, request.Status);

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
    }
}
