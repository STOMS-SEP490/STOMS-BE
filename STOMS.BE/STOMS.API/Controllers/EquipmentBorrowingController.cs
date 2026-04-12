using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/equipment-borrowings")]
    public class EquipmentBorrowingController : ControllerBase
    {
        private readonly IEquipmentBorrowingService _service;
        private readonly IMapper _mapper;

        public EquipmentBorrowingController(
            IEquipmentBorrowingService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/equipment-borrowings/filter
        //[HttpGet("filter")]
        //public async Task<ActionResult<PagedResponse<EquipmentBorrowingResponse>>> GetFilter([FromQuery] EquipmentBorrowingFilterRequest request)
        //{
        //    var filter = _mapper.Map<EquipmentBorrowingBM>(request);

        //    var paged = await _service.GetPagedFilteredAsync(
        //        filter,
        //        request.PageNumber,
        //        request.PageSize);

        //    return Ok(_mapper.Map<PagedResponse<EquipmentBorrowingResponse>>(paged));
        //}

        // GET: api/equipment-borrowings/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<EquipmentBorrowingResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<EquipmentBorrowingResponse>(item));
        }

        // POST: api/equipment-borrowings
        [HttpPost]
        [Authorize(Roles = "6")]

        public async Task<ActionResult<EquipmentBorrowingResponse>> Create(EquipmentBorrowingCreateRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            var created = await _service.CreateAsync(
                _mapper.Map<EquipmentBorrowingBM>(request),userId.Value);

            var response = _mapper.Map<EquipmentBorrowingResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.EquipmentBorrowingId },
                response);
        }

        // PUT: api/equipment-borrowings/5
        //[HttpPut("{id:long}/handover-condition")]
        //public async Task<ActionResult<EquipmentBorrowingResponse>> Update(
        //    long id,
        //    EquipmentBorrowingUpdateRequest request)
        //{
        //    var updated = await _service.UpdateAsync(
        //        id,
        //        _mapper.Map<EquipmentBorrowingBM>(request));

        //    if (updated == null)
        //        return NotFound();

        //    return Ok(_mapper.Map<EquipmentBorrowingResponse>(updated));
        //}

        [HttpPut("/api/equipment-borrowings/{borrowingId:long}/handover")]
        [Authorize(Roles = "6")]

        public async Task<ActionResult<BorrowingResponse>> UpdateHandover(
    long borrowingId,
    [FromBody] EquipmentBorrowingUpdateRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            if (request == null || request.Items == null || !request.Items.Any())
                return BadRequest("Danh sách cập nhật không hợp lệ");

            try
            {
                var result = await _service.UpdateEquipmentBorrowingsAsync(
                    borrowingId,
                    _mapper.Map<EquipmentBorrowingUpdateBM>(request),
                    userId.Value);

                return Ok(_mapper.Map<BorrowingResponse>(result));
            }
            catch (ArgumentException ex)
            {
                // Map "not found" cases to 404
                if (ex.Message.Contains("không tồn tại", StringComparison.OrdinalIgnoreCase))
                    return NotFound(ex.Message);

                return BadRequest(ex.Message);
            }
        }
        // DELETE: api/equipment-borrowings/5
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
