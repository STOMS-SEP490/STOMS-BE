using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using STOMS.API.Models.RequestModel;
using STOMS.API.Models.ResponseModel;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;

namespace STOMS.API.Controllers
{
    [ApiController]
    [Route("api/attendances")]
    public class AttendanceController : ControllerBase
    {
        private readonly IAttendanceService _service;
        private readonly IMapper _mapper;
        private readonly IImageStorageService _imageStorage;
        private readonly IFaceRecognitionService _faceRecognition;

        public AttendanceController(
            IAttendanceService service,
            IMapper mapper,
            IImageStorageService imageStorage,
            IFaceRecognitionService faceRecognition)
        {
            _service = service;
            _mapper = mapper;
            _imageStorage = imageStorage;
            _faceRecognition = faceRecognition;
        }

        // GET: api/attendances/filter
        [HttpGet("filter")]
        [Authorize]
        public async Task<ActionResult<PagedResponse<AttendanceResponse>>> GetFilter([FromQuery] AttendanceFilterRequest request)
        {
            var filter = _mapper.Map<AttendanceBM>(request);
            var paged = await _service.GetPagedFilteredAsync(filter, request.PageNumber, request.PageSize);
            return Ok(_mapper.Map<PagedResponse<AttendanceResponse>>(paged));
        }

        // GET: api/attendances/1
        [HttpGet("{id:long}")]
        public async Task<ActionResult<AttendanceResponse>> GetById(long id)
        {
            var item = await _service.GetByIdAsync(id, includeDetails: true);
            if (item == null)
                return NotFound();
            return Ok(_mapper.Map<AttendanceResponse>(item));
        }

        // POST: api/attendances
        [HttpPost]
        public async Task<ActionResult<AttendanceResponse>> Create(AttendanceCreateRequest request)
        {
            var created = await _service.CreateAsync(_mapper.Map<AttendanceBM>(request));
            var response = _mapper.Map<AttendanceResponse>(created);
            return CreatedAtAction(nameof(GetById), new { id = response.AttendanceId }, response);
        }

        // PUT: api/attendances/5
        [HttpPut("{id:long}")]
        public async Task<ActionResult<AttendanceResponse>> Update(long id, AttendanceUpdateRequest request)
        {
            var updated = await _service.UpdateAsync(id, _mapper.Map<AttendanceBM>(request));
            if (updated == null)
                return NotFound();
            return Ok(_mapper.Map<AttendanceResponse>(updated));
        }

        // DELETE: api/attendances/5
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> Delete(long id)
        {
            var ok = await _service.DeleteAsync(id);
            if (!ok)
                return NotFound();
            return NoContent();
        }

        // POST: /api/attendances/delegations
        [HttpPost("/api/attendances/delegations")]
        [Authorize]
        public async Task<IActionResult> DelegateAttendance([FromBody] AttendanceDelegateRequest request)
        {
            if (request == null)
                return BadRequest("Request không hợp lệ");

            var roleId = GetRoleIdFromClaims();
            if (roleId != (short)StaffRole.TeamLeader)
                return StatusCode(403, "Chỉ Trưởng nhóm mới được uỷ quyền điểm danh.");

            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            try
            {
                await _service.DelegateAttendanceAsync(
                    request.SessionId,
                    request.DelegateToMemberId,
                    request.PreviousAttendanceByMemberId,
                    memberId.Value);

                return NoContent();
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
        }

        // POST: /api/attendances/checkin
        [HttpPost("/api/attendances/checkin")]
        [Authorize]
        public async Task<ActionResult<AttendanceCheckInBatchResponse>> CheckIn([FromForm] AttendanceCheckInBatchRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            if (request.Items == null || request.Items.Count == 0)
                return BadRequest(new { message = "Danh sách điểm danh không được rỗng." });

            if (request.Image == null || request.Image.Length == 0)
                return BadRequest(new { message = "Vui lòng upload ảnh check-in." });

            try
            {
                string imgUrl;
                using var stream = request.Image.OpenReadStream();
                imgUrl = await _imageStorage.UploadAttendanceImageAsync(
                    request.SessionId, memberId.Value, "checkin",
                    stream, request.Image.FileName, request.Image.ContentType, request.Image.Length);

                var items = request.Items
                    .Select(x => (x.AttendanceId, x.Note))
                    .ToList<(long AttendanceId, string? Note)>();

                var (checkedIn, skippedAttendanceIds) = await _service.CheckInBatchAsync(
                    request.SessionId, items, imgUrl, memberId.Value);

                return Ok(new AttendanceCheckInBatchResponse
                {
                    CheckedIn = _mapper.Map<List<AttendanceResponse>>(checkedIn),
                    SkippedAttendanceIds = skippedAttendanceIds.ToList()
                });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
        }

        // POST: /api/attendances/checkout
        [HttpPost("/api/attendances/checkout")]
        [Authorize]
        public async Task<ActionResult<AttendanceCheckOutBatchResponse>> CheckOut([FromForm] AttendanceCheckOutBatchRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            if (request.Items == null || request.Items.Count == 0)
                return BadRequest(new { message = "Danh sách điểm danh không được rỗng." });

            if (request.Image == null || request.Image.Length == 0)
                return BadRequest(new { message = "Vui lòng upload ảnh check-out." });

            try
            {
                string imgUrl;
                using var stream = request.Image.OpenReadStream();
                imgUrl = await _imageStorage.UploadAttendanceImageAsync(
                    request.SessionId, memberId.Value, "checkout",
                    stream, request.Image.FileName, request.Image.ContentType, request.Image.Length);

                var items = request.Items
                    .Select(x => (x.AttendanceId, x.Note))
                    .ToList<(long AttendanceId, string? Note)>();

                var (checkedOut, notCheckedInAttendanceIds) = await _service.CheckOutBatchAsync(
                    request.SessionId, items, imgUrl, memberId.Value);

                var message = notCheckedInAttendanceIds.Count > 0
                    ? "Có bản ghi chưa check-in nên không thể check-out"
                    : "";

                return Ok(new AttendanceCheckOutBatchResponse
                {
                    CheckedOut = _mapper.Map<List<AttendanceResponse>>(checkedOut),
                    NotCheckedInAttendanceIds = notCheckedInAttendanceIds.ToList(),
                    Message = message
                });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
        }

        // POST: /api/attendances/{attendanceId}/reset
        [HttpPost("/api/attendances/{attendanceId:long}/reset")]
        [Authorize]
        public async Task<ActionResult<AttendanceResponse>> ResetAttendance(
            long attendanceId,
            [FromBody] AttendanceResetRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            try
            {
                var result = await _service.ResetAttendanceAsync(attendanceId, request.IsCheckIn, request.Note, memberId.Value);
                return Ok(_mapper.Map<AttendanceResponse>(result));
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
        }

        // POST: /api/attendances/recognize-group-photo
        [HttpPost("/api/attendances/recognize-group-photo")]
        [Authorize]
        public async Task<ActionResult<AttendanceFaceRecognizeResponse>> RecognizeGroupPhoto(
            [FromForm] AttendanceFaceRecognizeRequest request)
        {
            var memberId = GetMemberIdFromClaims();
            if (memberId == null)
                return Unauthorized();

            if (request.ImageFile == null || request.ImageFile.Length == 0)
                return BadRequest(new { message = "Vui lòng upload ảnh tập thể." });

            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/webp" };
            if (!allowedTypes.Contains(request.ImageFile.ContentType, StringComparer.OrdinalIgnoreCase))
                return BadRequest(new { message = "Chỉ chấp nhận ảnh JPG, PNG, WebP." });

            const long maxSizeBytes = 5 * 1024 * 1024; // 5MB
            if (request.ImageFile.Length > maxSizeBytes)
                return BadRequest(new { message = "Ảnh không được vượt quá 5MB. Vui lòng chọn ảnh nhỏ hơn." });

            try
            {
                using var stream = request.ImageFile.OpenReadStream();
                var result = await _faceRecognition.RecognizeGroupPhotoAsync(
                    request.SessionId,
                    memberId.Value,
                    stream,
                    request.ImageFile.ContentType);

                return Ok(new AttendanceFaceRecognizeResponse
                {
                    SessionId = result.SessionId,
                    TotalFacesDetected = result.TotalFacesDetected,
                    MatchedAttendanceIds = result.MatchedAttendanceIds,
                    MatchedResults = result.MatchedResults.Select(r => new FaceMatchResult
                    {
                        AttendanceId = r.AttendanceId,
                        TargetMemberId = r.TargetMemberId,
                        FullName = r.FullName,
                        Similarity = r.Similarity,
                        DetectedFaceIndex = r.DetectedFaceIndex,
                        BoundingBox = new BoundingBoxResponse
                        {
                            Left = r.BoundingBox.Left,
                            Top = r.BoundingBox.Top,
                            Width = r.BoundingBox.Width,
                            Height = r.BoundingBox.Height
                        }
                    }).ToList(),
                    DetectedFaces = result.DetectedFaces.Select(f => new DetectedFaceResponse
                    {
                        FaceIndex = f.FaceIndex,
                        IsMatched = f.IsMatched,
                        BoundingBox = new BoundingBoxResponse
                        {
                            Left = f.BoundingBox.Left,
                            Top = f.BoundingBox.Top,
                            Width = f.BoundingBox.Width,
                            Height = f.BoundingBox.Height
                        }
                    }).ToList(),
                    UnmatchedFaceCount = result.UnmatchedFaceCount,
                    Message = result.Message
                });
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

        private long? GetRoleIdFromClaims()
        {
            var claim = User.FindFirst("roleId");
            if (claim == null)
                return null;
            return long.TryParse(claim.Value, out var id) ? id : null;
        }
    }
}
