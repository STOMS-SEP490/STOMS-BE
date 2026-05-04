using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;
using System.Text.Json;
using static Google.Apis.Requests.BatchRequest;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/task-reports")]
    public class TaskReportController : ControllerBase
    {
        private readonly ITaskReportService _service;
        private readonly IImageStorageService _imageStorageService;
        private readonly IMapper _mapper;

        public TaskReportController(
            ITaskReportService service,
            IImageStorageService imageStorageService,
            IMapper mapper)
        {
            _service = service;
            _imageStorageService = imageStorageService;
            _mapper = mapper;
        }

        // GET: api/task-reports/filter
        [HttpGet("filter")]
        [Authorize]
        public async Task<ActionResult<PagedResponse<TaskReportResponse>>> GetFilter([FromQuery] TaskReportFilterRequest request)
        {
            var filter = _mapper.Map<TaskReportBM>(request);

            var paged = await _service.GetPagedFilteredAsync(
                filter,
                request.PageNumber,
                request.PageSize);

            var response = _mapper.Map<PagedResponse<TaskReportResponse>>(paged);
            return Ok(response);
        }

        // GET: api/task-reports/1
        [HttpGet("{id:long}")]
        [Authorize]
        public async Task<ActionResult<TaskReportResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<TaskReportResponse>(item));
        }

        // POST: api/task-reports — member khai báo task + expenses (upload payment images)
        [HttpPost]
        [Authorize]
        public async Task<ActionResult<TaskReportResponse>> Create([FromForm] TaskReportSubmitRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            // Gom tất cả ExpensesJson từ form (Swagger có thể gửi nhiều field cùng tên)
            List<TaskReportSubmitExpenseItemRequest> expenseItems = new();
            var rawValues = Request.Form["ExpensesJson"];
            if (rawValues.Count > 0)
            {
                try
                {
                    var options = new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        AllowTrailingCommas = true
                    };

                    foreach (var rawValue in rawValues)
                    {
                        if (string.IsNullOrWhiteSpace(rawValue))
                            continue;

                        var raw = rawValue.Trim();

                        // Trường hợp FE gửi nguyên mảng JSON: [...]
                        if (raw.StartsWith("[") && raw.EndsWith("]"))
                        {
                            var list = JsonSerializer.Deserialize<List<TaskReportSubmitExpenseItemRequest>>(raw, options);
                            if (list != null)
                                expenseItems.AddRange(list);
                        }
                        // Trường hợp FE gửi đúng 1 object: {...}
                        else if (raw.StartsWith("{") && raw.EndsWith("}"))
                        {
                            var single = JsonSerializer.Deserialize<TaskReportSubmitExpenseItemRequest>(raw, options);
                            if (single != null)
                                expenseItems.Add(single);
                        }
                        else
                        {
                            // Thử parse như JSON wrapper (ví dụ chuỗi JSON bên trong)
                            using var doc = JsonDocument.Parse(raw);
                            var root = doc.RootElement;

                            if (root.ValueKind == JsonValueKind.String)
                            {
                                var inner = root.GetString();
                                if (string.IsNullOrWhiteSpace(inner))
                                    throw new JsonException("Giá trị chuỗi rỗng.");

                                inner = inner.Trim();
                                if (inner.StartsWith("[") && inner.EndsWith("]"))
                                {
                                    var list = JsonSerializer.Deserialize<List<TaskReportSubmitExpenseItemRequest>>(inner, options);
                                    if (list != null)
                                        expenseItems.AddRange(list);
                                }
                                else if (inner.StartsWith("{") && inner.EndsWith("}"))
                                {
                                    var single = JsonSerializer.Deserialize<TaskReportSubmitExpenseItemRequest>(inner, options);
                                    if (single != null)
                                        expenseItems.Add(single);
                                }
                                else
                                {
                                    throw new JsonException("Giá trị ExpensesJson không phải JSON hợp lệ.");
                                }
                            }
                            else if (root.ValueKind == JsonValueKind.Array)
                            {
                                var list = JsonSerializer.Deserialize<List<TaskReportSubmitExpenseItemRequest>>(raw, options);
                                if (list != null)
                                    expenseItems.AddRange(list);
                            }
                            else if (root.ValueKind == JsonValueKind.Object)
                            {
                                var single = JsonSerializer.Deserialize<TaskReportSubmitExpenseItemRequest>(raw, options);
                                if (single != null)
                                    expenseItems.Add(single);
                            }
                            else
                            {
                                throw new JsonException("Root của ExpensesJson phải là mảng JSON hoặc object JSON.");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    return BadRequest(new { message = $"ExpensesJson không hợp lệ: {ex.Message}" });
                }
            }

            try
            {
                var expensesBm = new List<ExpenseSubmitItemBM>();
                if (expenseItems != null && expenseItems.Count > 0)
                {
                    foreach (var e in expenseItems)
                    {
                        string? paymentUrl = null;
                        if (e.PaymentImgIndex.HasValue)
                        {
                            if (e.Amount <= 0)
                                throw new ArgumentException("Số tiền khoản chi phải lớn hơn 0.");

                            if (string.IsNullOrWhiteSpace(e.Description))
                                throw new ArgumentException("Mô tả của khoản chi không được để trống.");

                            if (e.Description.Length > 255)
                                throw new ArgumentException("Mô tả của khoản chi không được vượt quá 255 ký tự.");

                            if (request.PaymentImgs == null || request.PaymentImgs.Count == 0)
                                throw new ArgumentException("PaymentImgs không được để trống khi có PaymentImgIndex.");

                            if (e.PaymentImgIndex.Value < 0 || e.PaymentImgIndex.Value >= request.PaymentImgs.Count)
                                throw new ArgumentException("PaymentImgIndex không hợp lệ.");

                            var file = request.PaymentImgs[e.PaymentImgIndex.Value];
                            if (file == null)
                                throw new ArgumentException("Định dạng file ảnh khoản chi không hợp lệ.");

                            await using var stream = file.OpenReadStream();
                            paymentUrl = await _imageStorageService.UploadExpensePaymentAsync(
                                memberId.Value,
                                request.RequestId ?? 0,
                                request.SessionId,
                                stream,
                                file.FileName,
                                file.ContentType ?? "",
                                file.Length);
                        }

                        expensesBm.Add(new ExpenseSubmitItemBM
                        {
                            Amount = e.Amount,
                            Description = e.Description,
                            PaymentImgUrl = paymentUrl
                        });
                    }
                }
                var created = await _service.SubmitTaskReportAsync(
                    memberId.Value,
                    request.RequestId,
                    request.SessionId,
                    request.Title,
                    request.Description,
                    request.StartAt,
                    request.EndAt,
                    expensesBm.Count > 0 ? expensesBm : null);
                var response = _mapper.Map<TaskReportResponse>(created);
                return CreatedAtAction(
               nameof(GetById),
               new { id = response.TaskReportId },
               response);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403,new { message = ex.Message });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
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

        // PUT: api/task-reports/5
        [HttpPut("{id:long}")]
        [Authorize]
        public async Task<ActionResult<TaskReportResponse>> Update(
            long id,
            TaskReportUpdateRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();
            try
            {
                var updated = await _service.UpdateAsync(
                id,
                _mapper.Map<TaskReportBM>(request), memberId.Value);

                if (updated == null)
                    return NotFound();
                return Ok(_mapper.Map<TaskReportResponse>(updated));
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

        // DELETE: api/task-reports/5
        [HttpDelete("{id:long}")]
        [Authorize]
        public async Task<IActionResult> Delete(long id)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            try
            {
                var ok = await _service.DeleteTaskReportForOwnerAsync(id, memberId.Value);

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
    }
}
