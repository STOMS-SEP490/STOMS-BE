using AutoMapper;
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

            var paged = await _service.GetPagedFilteredAsync(
                filter,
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
                return NotFound();

            return Ok(_mapper.Map<ContractResponse>(item));
        }

        // POST: api/contracts
        [HttpPost]
        public async Task<ActionResult<ContractResponse>> Create(ContractCreateRequest request)
        {
            var created = await _service.CreateAsync(
                _mapper.Map<ContractBM>(request));

            var response = _mapper.Map<ContractResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.ContractId },
                response);
        }

        // PUT: api/contracts/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<ContractResponse>> Update(
            long id,
            ContractInfoUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<ContractBM>(request));

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<ContractResponse>(updated));
        }
        // PUT: api/contracts/5/contract-status

        [HttpPut("{id:long}/contract-status")]
        public async Task<ActionResult<ContractResponse>> UpdatePaymentStatus(long id)
        {
            // Gọi service mark paid
            var updated = await _service.MarkAsPaidAsync(id);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<ContractResponse>(updated));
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
    }
}
