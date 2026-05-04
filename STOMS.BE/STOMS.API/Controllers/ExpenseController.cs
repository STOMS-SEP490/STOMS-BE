using AutoMapper;
using DocumentFormat.OpenXml.ExtendedProperties;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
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
            item.CreateByMember = null; 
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

    // POST: api/expenses - member tạo expense cho task report
    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ExpenseResponse>> Create([FromForm] ExpenseCreateRequest request)
    {
        var memberId = GetMemberIdFromClaims();
        var isManager = User.IsInRole("1");

        if (memberId == null)
            return Unauthorized();

        if (request == null)
            return BadRequest(new { message = "Body yêu cầu không được để trống." });

        if (request.Amount <= 0)
            return BadRequest(new { message = "Số tiền expense phải lớn hơn 0." });

        if (string.IsNullOrWhiteSpace(request.Description))
            return BadRequest(new { message = "Description không được để trống." });

        try
        {
            await using var stream = request.PaymentImg?.OpenReadStream();
            if (isManager)
            {
                if (request.WalletId == null || request.WalletId <= 0)
                    return BadRequest(new { message = "WalletId không hợp lệ." });

                var created = await _service.CreateExpenseByManagerAsync(
                    memberId.Value,
                    request.WalletId.Value,
                    request.Amount,
                    request.Description,
                    stream,
                    request.PaymentImg?.FileName,
                    request.PaymentImg?.ContentType,
                    request.PaymentImg?.Length);

                var createdResponse = _mapper.Map<ExpenseResponse>(created);
                return CreatedAtAction(
                    nameof(GetById),
                    new { id = createdResponse.ExpenseId },
                    createdResponse);
            }
            else
            {
                if (!request.TaskReportId.HasValue || request.TaskReportId.Value <= 0)
                    return BadRequest(new { message = "TaskReportId không hợp lệ." });

                var created = await _service.CreateForTaskReportAsync(
                    memberId.Value,
                    request.TaskReportId.Value,
                    request.Amount,
                    request.Description,
                    stream,
                    request.PaymentImg?.FileName,
                    request.PaymentImg?.ContentType,
                    request.PaymentImg?.Length);

                var createdResponse = _mapper.Map<ExpenseResponse>(created);
                return CreatedAtAction(
                    nameof(GetById),
                    new { id = createdResponse.ExpenseId },
                    createdResponse);
            }
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // PUT: api/expenses/5
    [HttpPut("{id:long}")]
    [Authorize]
    public async Task<ActionResult<ExpenseResponse>> Update(
        long id,
        [FromForm] ExpenseUpdateRequest request)
    {
        var memberId = GetMemberIdFromClaims();
        if (memberId == null)
            return Unauthorized();

        if (request == null)
            return BadRequest("Body yêu cầu không được để trống.");

        try
        {
            await using var stream = request.PaymentImg?.OpenReadStream();
            var updated = await _service.UpdatePendingExpenseForTaskReportOwnerAsync(
                id,
                memberId.Value,
                request.Amount,
                request.Description,
                stream,
                request.PaymentImg?.FileName,
                request.PaymentImg?.ContentType,
                request.PaymentImg?.Length);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<ExpenseResponse>(updated));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    // DELETE: api/expenses/5
    [HttpDelete("{id:long}")]
    [Authorize]
    public async Task<IActionResult> Delete(long id)
    {
        var memberId = GetMemberIdFromClaims();
        if (memberId == null)
            return Unauthorized();

        try
        {
            var ok = await _service.DeletePendingExpenseForTaskReportOwnerAsync(id, memberId.Value);
            if (!ok)
                return NotFound();

            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    // PUT: api/expenses/approve (Manager only)
    [HttpPut("approve")]
    [Authorize(Roles = "1")]
    public async Task<ActionResult<IReadOnlyList<ExpenseResponse>>> Approve(
        [FromBody] ExpenseApproveRequest request)
    {
        var memberId = GetMemberIdFromClaims();
        if (memberId == null)
            return Unauthorized();

        if (request == null)
            return BadRequest("Body yêu cầu không được để trống.");

        if (request.WalletId <= 0)
            return BadRequest("WalletId không hợp lệ.");

        if (request.ExpenseIds == null || request.ExpenseIds.Count == 0)
            return BadRequest("Danh sách expenseId không được để trống.");

        try
        {
            var result = await _service.ApproveExpensesAsync(
                request.WalletId,
                request.ExpenseIds,
                memberId.Value);

            if (result == null || result.Count == 0)
                return NoContent();

            return Ok(_mapper.Map<IReadOnlyList<ExpenseResponse>>(result));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    // PUT: api/expenses/reject (Manager only) 
    [HttpPut("reject")]
    [Authorize(Roles = "1")]
    public async Task<ActionResult<ExpenseResponse>> Reject(
        [FromBody] ExpenseRejectRequest request)
    {
        var memberId = GetMemberIdFromClaims();
        if (memberId == null)
            return Unauthorized();

        if (request == null)
            return BadRequest(new { message = "Body yêu cầu không được để trống." });

        if (request.ExpenseId <= 0)
            return BadRequest(new { message = "ExpenseId không hợp lệ." });

        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(new { message = "Lý do reject không được để trống." });

        try
        {
            var result = await _service.RejectExpenseAsync(
                request.ExpenseId,
                request.Reason, memberId.Value);

            return Ok(_mapper.Map<ExpenseResponse>(result));
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private long? GetMemberIdFromClaims()
    {
        var memberClaim = User.FindFirst("memberId");
        if (memberClaim == null)
            return null;

        return long.TryParse(memberClaim.Value, out var id) ? id : null;
    }
   
}

