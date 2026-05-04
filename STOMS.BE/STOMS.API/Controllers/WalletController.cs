using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers;

[ApiController]
[Route("api/wallets")]
public class WalletController : ControllerBase
{
    private readonly IWalletService _service;
    private readonly IContributionService _contributionService;
    private readonly IMapper _mapper;

    private const long MaxPaymentImgSizeBytes = 10 * 1024 * 1024; // 10 MB

    public WalletController(IWalletService service, IContributionService contributionService, IMapper mapper)
    {
        _service = service;
        _contributionService = contributionService;
        _mapper = mapper;
    }

    // GET: api/wallets/filter
    [HttpGet("filter")]
    [Authorize]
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
    [Authorize]
    public async Task<ActionResult<WalletResponse>> GetById(long id)
    {
        var detail = await _service.GetDetailAsync(id);

        if (detail == null)
            return NotFound();

        return Ok(_mapper.Map<WalletResponse>(detail));
    }

    // POST: api/wallets - member tạo ví, balance mặc định = 0
    [HttpPost]
    [Authorize(Roles ="1")]
    public async Task<ActionResult<WalletResponse>> Create(WalletCreateRequest request)
    {
        var memberId = GetMemberIdFromClaims();
        if (memberId == null)
            return Unauthorized();

        if (request == null)
            return BadRequest("Body yêu cầu không được để trống.");

        if (string.IsNullOrWhiteSpace(request.WalletName))
            return BadRequest("WalletName không được để trống.");

        try
        {
            var created = await _service.CreateForMemberAsync(
                memberId.Value,
                request.WalletName,
                request.Description);

            var response = _mapper.Map<WalletResponse>(created);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.WalletId },
                response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    // PUT: api/wallets/5 - chỉ owner hoặc manager được sửa name/description
    [HttpPut("{id:long}")]
    [Authorize(Roles = "1")]
    public async Task<ActionResult<WalletResponse>> Update(
        long id,
        WalletUpdateRequest request)
    {
        var memberId = GetMemberIdFromClaims();
        if (memberId == null)
            return Unauthorized();

        if (request == null)
            return BadRequest("Body yêu cầu không được để trống.");

        if (string.IsNullOrWhiteSpace(request.WalletName))
            return BadRequest("WalletName không được để trống.");

        var isManager = User.IsInRole("1");

        try
        {
            var updated = await _service.UpdateForAuthorizedAsync(
                id,
                memberId.Value,
                isManager,
                request.WalletName,
                request.Description);

            if (updated == null)
                return NotFound();

            return Ok(_mapper.Map<WalletResponse>(updated));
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

    // DELETE: api/wallets/5 - chỉ owner hoặc manager được xoá, và ví chưa có transaction
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "1")]
    public async Task<IActionResult> Delete(long id)
    {
        var memberId = GetMemberIdFromClaims();
        if (memberId == null)
            return Unauthorized();

        var isManager = User.IsInRole("1");

        try
        {
            var ok = await _service.DeleteForAuthorizedAsync(
                id,
                memberId.Value,
                isManager);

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

    // POST: api/wallets/5/contributions — member đóng góp quỹ (upload payment image lên Cloudinary)
    [HttpPost("{walletId:long}/contributions")]
    [Authorize]
    [RequestSizeLimit(MaxPaymentImgSizeBytes)]
    public async Task<ActionResult<ContributionResponse>> SubmitContribution(
        long walletId,
        [FromForm] ContributionSubmitRequest request)
    {
        var memberId = GetMemberIdFromClaims();
        if (memberId == null)
            return Unauthorized();

        if (request == null)
            return BadRequest(new { message = "Body yêu cầu không được để trống." });

        if (request.Amount <= 0)
            return BadRequest(new { message = "Số tiền đóng góp phải lớn hơn 0." });

        if (request.PaymentImg == null || request.PaymentImg.Length == 0)
            return BadRequest(new { message = "Vui lòng upload ảnh thanh toán." });

        try
        {
            await using var stream = request.PaymentImg.OpenReadStream();
            var created = await _contributionService.SubmitContributionAsync(
                walletId,
                memberId.Value,
                request.Amount,
                request.Description,
                stream,
                request.PaymentImg.FileName,
                request.PaymentImg.ContentType ?? "",
                request.PaymentImg.Length);

            return Ok(_mapper.Map<ContributionResponse>(created));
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

