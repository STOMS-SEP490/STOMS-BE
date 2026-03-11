using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers;

[ApiController]
[Route("api/wallets")]
public class WalletController : ControllerBase
{
    private readonly IWalletService _service;
    private readonly IMapper _mapper;

    public WalletController(IWalletService service, IMapper mapper)
    {
        _service = service;
        _mapper = mapper;
    }

    // GET: api/wallets/filter
    [HttpGet("filter")]
    public async Task<ActionResult<PagedResponse<WalletResponse>>> GetFilter([FromQuery] WalletFilterRequest request)
    {
        var filter = _mapper.Map<WalletBM>(request);

        var paged = await _service.GetPagedFilteredAsync(
            filter,
            request.PageNumber,
            request.PageSize);

        return Ok(_mapper.Map<PagedResponse<WalletResponse>>(paged));
    }

    // GET: api/wallets/1
    [HttpGet("{id:long}")]
    public async Task<ActionResult<WalletResponse>> GetById(long id)
    {
        var item = await _service.GetByIdAsync(id, includeDetails: true);

        if (item == null)
            return NotFound();

        return Ok(_mapper.Map<WalletResponse>(item));
    }

    // POST: api/wallets
    [HttpPost]
    public async Task<ActionResult<WalletResponse>> Create(WalletCreateRequest request)
    {
        var created = await _service.CreateAsync(
            _mapper.Map<WalletBM>(request));

        var response = _mapper.Map<WalletResponse>(created);

        return CreatedAtAction(
            nameof(GetById),
            new { id = response.WalletId },
            response);
    }

    // PUT: api/wallets/5
    [HttpPut("{id:long}")]
    public async Task<ActionResult<WalletResponse>> Update(
        long id,
        WalletUpdateRequest request)
    {
        var updated = await _service.UpdateAsync(
            id,
            _mapper.Map<WalletBM>(request));

        if (updated == null)
            return NotFound();

        return Ok(_mapper.Map<WalletResponse>(updated));
    }

    // DELETE: api/wallets/5
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var ok = await _service.DeleteAsync(id);

        if (!ok)
            return NotFound();

        return NoContent();
    }
}

