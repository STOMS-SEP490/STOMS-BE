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
    [Route("api/contracts")]
    public class ContractController : ControllerBase
    {
        private readonly IContractService _service;
        private readonly IMapper _mapper;

        public ContractController(
            IContractService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/contracts/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<ContractResponse>>> GetFilter([FromQuery] ContractFilterRequest request)
        {
            var filter = _mapper.Map<ContractBM>(request);

            var paged = await _service.GetPagedFilteredByCreatedAtRangeAsync(
                filter,
                request.StartAt,
                request.EndAt,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<ContractResponse>>(paged));
        }

        // GET: api/contracts/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<ContractResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound("Hợp đồng không tồn tại.");

            return Ok(_mapper.Map<ContractResponse>(item));
        }

        // POST: api/contracts
        [HttpPost]
        [Authorize]
        public async Task<ActionResult<ContractResponse>> Create(ContractCreateRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            try
            {
                var model = _mapper.Map<ContractBM>(request);
                model.CreatedByMemberId = memberId.Value;

                var created = await _service.CreateAsync(model);

                var response = _mapper.Map<ContractResponse>(created);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = response.ContractId },
                    response);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT: api/contracts/5
        [HttpPut("{id:long}")]
        [Authorize]
        public async Task<ActionResult<ContractResponse>> Update(
            long id,
            ContractInfoUpdateRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            var existing = await _service.GetByIdAsync(id, includeDetails: false);
            if (existing == null)
                return NotFound("Hợp đồng không tồn tại.");

            if (existing.CreatedByMemberId != memberId.Value)
                return Forbid();

            try
            {
                var updated = await _service.UpdateAsync(
                    id,
                    _mapper.Map<ContractBM>(request));

                if (updated == null)
                    return NotFound("Hợp đồng không tồn tại.");

                return Ok(_mapper.Map<ContractResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }
        // PUT: api/contracts/5/mark-paid

        [HttpPut("{id:long}/mark-paid")]
        [Authorize]
        public async Task<ActionResult<ContractResponse>> UpdatePaymentStatus(long id)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            var existing = await _service.GetByIdAsync(id, includeDetails: false);
            if (existing == null)
                return NotFound("Hợp đồng không tồn tại.");

            if (existing.CreatedByMemberId != memberId.Value)
                return Forbid();

            try
            {
                // Cập nhật trạng thái thanh toán: false -> true
                var updated = await _service.MarkAsPaidAsync(id);

                if (updated == null)
                    return NotFound("Hợp đồng không tồn tại.");

                return Ok(_mapper.Map<ContractResponse>(updated));
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }


        // DELETE: api/contracts/5
        //[HttpDelete("{id:long}")]
        //public async Task<IActionResult> Delete(long id)
        //{
        //    var ok = await _service.DeleteAsync(id);

        //    if (!ok)
        //        return NotFound();

        //    return NoContent();
        //}

        private long? GetMemberIdFromClaims()
        {
            var memberClaim = User.FindFirst("memberId");
            if (memberClaim == null)
                return null;

            return long.TryParse(memberClaim.Value, out var id) ? id : null;
        }
    }
}
