using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/borrowings")]
    public class BorrowingController : ControllerBase
    {
        private readonly IBorrowingService _service;
        private readonly IMapper _mapper;

        public BorrowingController(
            IBorrowingService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/borrowings/filter
        [HttpGet("filter")]
        [Authorize(Roles ="1,2,4,5,6")]

        public async Task<ActionResult<PagedResponse<BorrowingResponse>>> GetFilter([FromQuery] BorrowingFilterRequest request)
        {
            try
            {
                var filter = _mapper.Map<BorrowingBM>(request);

                var paged = await _service.GetPagedFilteredAsync(
                    filter,
                    request.PageNumber,
                    request.PageSize);
                var result = _mapper.Map<PagedResponse<BorrowingResponse>>(paged);

                foreach (var item in result.Items)
                {
                    item.BorrowingEquipmentDetail = null;
                }

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // GET: api/borrowings/1
        [HttpGet("{id:long}")]
        [Authorize(Roles = "1,2,4,5,6")]
        public async Task<ActionResult<BorrowingResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<BorrowingResponse>(item));
        }

        // POST: api/borrowings
        [HttpPost]
        [Authorize(Roles = "6")]
        public async Task<ActionResult<BorrowingResponse>> Create(BorrowingCreateRequest request)
        {
            var userId = GetUserIdFromClaims();
            if (userId == null)
                return Unauthorized();
            if (request == null)
                return BadRequest("Body yêu cầu không được để trống.");

            try
            {
                var created = await _service.CreateAsync(
                    _mapper.Map<BorrowingBM>(request), userId.Value);

                var response = _mapper.Map<BorrowingResponse>(created);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = response.BorrowingId },
                    response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }
        
        // PUT: api/borrowings/5/info
        //[HttpPut("{id:long}/info")]
        //public async Task<ActionResult<BorrowingResponse>> Update(
        //    long id,
        //    BorrowingInfoUpdateRequest request)
        //{
        //    var updated = await _service.UpdateAsync(
        //        id,
        //        _mapper.Map<BorrowingBM>(request));

        //    if (updated == null)
        //        return NotFound();

        //    return Ok(_mapper.Map<BorrowingResponse>(updated));
        //}

        // PUT: api/equipments/5/status
        //[HttpPut("{id:long}/status")]
        //public async Task<ActionResult<BorrowingResponse>> UpdateStatus(
        //    long id,
        //    BorrowingStatusUpdateRequest request)
        //{
        //    var updated = await _service.UpdateStatusAsync(id, request.Status);

        //    if (updated == null)
        //        return NotFound();

        //    return Ok(_mapper.Map<BorrowingResponse>(updated));
        //}

        // DELETE: api/borrowings/5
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
