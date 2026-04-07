using AutoMapper;
using Microsoft.AspNetCore.Authorization;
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
    private const long MaxPaymentImgSizeBytes = 10 * 1024 * 1024; // 10 MB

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

        // Trả về kèm Member (FullName); không trả Transaction ở list để giảm tải
        var items = _mapper.Map<IReadOnlyList<ContributionResponse>>(paged.Items);
        foreach (var item in items)
        {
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
    [Authorize]
    [RequestSizeLimit(MaxPaymentImgSizeBytes)]
    public async Task<ActionResult<ContributionResponse>> Create([FromForm] ContributionCreateRequest request)
    {
        var memberId = GetMemberIdFromClaims();
        if (memberId == null)
            return Unauthorized();

        if (request == null)
            return BadRequest("Body yêu cầu không được để trống.");
        if (request.WalletId <= 0)
            return BadRequest("WalletId không hợp lệ.");
        if (request.Amount <= 0)
            return BadRequest("Số tiền đóng góp phải lớn hơn 0.");
        if (request.PaymentImg == null)
            return BadRequest("Vui lòng upload ảnh thanh toán.");

        await using var stream = request.PaymentImg.OpenReadStream();
        var created = await _service.SubmitContributionAsync(
            request.WalletId,
            memberId.Value,
            request.Amount,
            request.Description,
            stream,
            request.PaymentImg.FileName,
            request.PaymentImg.ContentType ?? "",
            request.PaymentImg.Length);

        var response = _mapper.Map<ContributionResponse>(created);

        return CreatedAtAction(
            nameof(GetById),
            new { id = response.ContributionId },
            response);
    }

    private long? GetMemberIdFromClaims()
    {
        var memberClaim = User.FindFirst("memberId");
        if (memberClaim == null)
            return null;

        return long.TryParse(memberClaim.Value, out var id) ? id : null;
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

