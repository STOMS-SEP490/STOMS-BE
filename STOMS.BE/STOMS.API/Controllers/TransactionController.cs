using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/transactions")]
    public class TransactionController : ControllerBase
    {
        private readonly ITransactionService _service;
        private readonly IMapper _mapper;

        public TransactionController(
            ITransactionService service,
            IMapper mapper)
        {
            _service = service;
            _mapper = mapper;
        }

        // GET: api/transactions/filter
        [HttpGet("filter")]
        public async Task<ActionResult<PagedResponse<TransactionResponse>>> GetFilter([FromQuery] TransactionFilterRequest request)
        {
            var filter = _mapper.Map<TransactionBM>(request);

            var paged = await _service.GetPagedFilteredByTransactionDateRangeAsync(
                filter,
                request.StartAt,
                request.EndAt,
                request.PageNumber,
                request.PageSize);

            return Ok(_mapper.Map<PagedResponse<TransactionResponse>>(paged));
        }

        // GET: api/transactions/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<TransactionResponse>> GetById(long id)
        {
            var detail = await _service.GetDetailAsync(id);

            if (detail == null)
                return NotFound();

            return Ok(_mapper.Map<TransactionResponse>(detail));
        }

        // POST: api/transactions
        //[HttpPost]
        //public async Task<ActionResult<TransactionResponse>> Create(TransactionCreateRequest request)
        //{
        //    var created = await _service.CreateAsync(
        //        _mapper.Map<TransactionBM>(request));

        //    var response = _mapper.Map<TransactionResponse>(created);

        //    return CreatedAtAction(
        //        nameof(GetById),
        //        new { id = response.TransactionId },
        //        response);
        //}

        // PUT: api/transactions/5
        //[HttpPut("{id:long}")]
        //public async Task<ActionResult<TransactionResponse>> Update(
        //    long id,
        //    TransactionUpdateRequest request)
        //{
        //    var updated = await _service.UpdateAsync(
        //        id,
        //        _mapper.Map<TransactionBM>(request));

        //    if (updated == null)
        //        return NotFound();

        //    return Ok(_mapper.Map<TransactionResponse>(updated));
        //}

        // DELETE: api/transactions/5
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
