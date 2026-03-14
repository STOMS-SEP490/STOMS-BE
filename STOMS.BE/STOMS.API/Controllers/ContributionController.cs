using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers;

[ApiController]
[Route("api/contributions")]
public class ContributionController : ControllerBase
{
    private readonly IContributionService _service;
    private readonly IMapper _mapper;

    public ContributionController(IContributionService service, IMapper mapper)
    {
        _service = service;
        _mapper = mapper;
    }

    // GET: api/contributions/filter
    [HttpGet("filter")]
    public async Task<ActionResult<PagedResponse<ContributionResponse>>> GetFilter([FromQuery] ContributionFilterRequest request)
    {
        var filter = _mapper.Map<ContributionBM>(request);

        var paged = await _service.GetPagedFilteredAsync(
            filter,
            request.PageNumber,
            request.PageSize);

        // Không include thêm thông tin (Member, Transaction) ở API filter
        var items = _mapper.Map<IReadOnlyList<ContributionResponse>>(paged.Items);
        foreach (var item in items)
        {
            item.Member = null;
            item.Transaction = null;
        }

        var response = new PagedResponse<ContributionResponse>
        {
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalItems = paged.TotalItems,
            TotalPages = paged.TotalPages,
            Items = items
        };

        return Ok(response);
    }

    // GET: api/contributions/1
    [HttpGet("{id:long}")]
    public async Task<ActionResult<ContributionResponse>> GetById(long id)
    {
        var item = await _service.GetByIdAsync(id, includeDetails: true);

        if (item == null)
            return NotFound();

        return Ok(_mapper.Map<ContributionResponse>(item));
    }

    // POST: api/contributions
    [HttpPost]
    public async Task<ActionResult<ContributionResponse>> Create(ContributionCreateRequest request)
    {
        var created = await _service.CreateAsync(
            _mapper.Map<ContributionBM>(request));

        var response = _mapper.Map<ContributionResponse>(created);

        return CreatedAtAction(
            nameof(GetById),
            new { id = response.ContributionId },
            response);
    }

    // PUT: api/contributions/5
    [HttpPut("{id:long}")]
    public async Task<ActionResult<ContributionResponse>> Update(
        long id,
        ContributionUpdateRequest request)
    {
        var updated = await _service.UpdateAsync(
            id,
            _mapper.Map<ContributionBM>(request));

        if (updated == null)
            return NotFound();

        return Ok(_mapper.Map<ContributionResponse>(updated));
    }

    // DELETE: api/contributions/5
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var ok = await _service.DeleteAsync(id);

        if (!ok)
            return NotFound();

        return NoContent();
    }
}

