using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers;

[ApiController]
[Route("api/expenses")]
public class ExpenseController : ControllerBase
{
    private readonly IExpenseService _service;
    private readonly IMapper _mapper;

    public ExpenseController(IExpenseService service, IMapper mapper)
    {
        _service = service;
        _mapper = mapper;
    }

    // GET: api/expenses/filter
    [HttpGet("filter")]
    public async Task<ActionResult<PagedResponse<ExpenseResponse>>> GetFilter([FromQuery] ExpenseFilterRequest request)
    {
        var filter = _mapper.Map<ExpenseBM>(request);

        var paged = await _service.GetPagedFilteredAsync(
            filter,
            request.PageNumber,
            request.PageSize);

        // Không include thêm thông tin (ApprovedByMember, TaskReport, Transaction) ở API filter
        var items = _mapper.Map<IReadOnlyList<ExpenseResponse>>(paged.Items);
        foreach (var item in items)
        {
            item.ApprovedByMember = null;
            item.TaskReport = null;
            item.Transaction = null;
        }

        var response = new PagedResponse<ExpenseResponse>
        {
            PageNumber = paged.PageNumber,
            PageSize = paged.PageSize,
            TotalItems = paged.TotalItems,
            TotalPages = paged.TotalPages,
            Items = items
        };

        return Ok(response);
    }

    // GET: api/expenses/1
    [HttpGet("{id:long}")]
    public async Task<ActionResult<ExpenseResponse>> GetById(long id)
    {
        var item = await _service.GetByIdAsync(id, includeDetails: true);

        if (item == null)
            return NotFound();

        return Ok(_mapper.Map<ExpenseResponse>(item));
    }

    // POST: api/expenses
    [HttpPost]
    public async Task<ActionResult<ExpenseResponse>> Create(ExpenseCreateRequest request)
    {
        var created = await _service.CreateAsync(
            _mapper.Map<ExpenseBM>(request));

        var response = _mapper.Map<ExpenseResponse>(created);

        return CreatedAtAction(
            nameof(GetById),
            new { id = response.ExpenseId },
            response);
    }

    // PUT: api/expenses/5
    [HttpPut("{id:long}")]
    public async Task<ActionResult<ExpenseResponse>> Update(
        long id,
        ExpenseUpdateRequest request)
    {
        var updated = await _service.UpdateAsync(
            id,
            _mapper.Map<ExpenseBM>(request));

        if (updated == null)
            return NotFound();

        return Ok(_mapper.Map<ExpenseResponse>(updated));
    }

    // DELETE: api/expenses/5
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var ok = await _service.DeleteAsync(id);

        if (!ok)
            return NotFound();

        return NoContent();
    }
}

