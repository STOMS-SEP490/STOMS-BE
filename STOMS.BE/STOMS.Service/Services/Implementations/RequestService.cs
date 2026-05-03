using AutoMapper;
using Microsoft.Extensions.Logging;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class RequestService : CrudService<Request, RequestBM>, IRequestService
    {
        private readonly IMapper _mapper;
        private readonly INotificationService _notificationService;
        private readonly ISessionService _sessionService;
        private readonly IAssignmentService _assignmentService;
        private readonly ILogger<RequestService> _logger;
        public RequestService(
            IUnitOfWork unitOfWork, 
            IMapper mapper, 
            INotificationService notificationService,
            ISessionService sessionService,
            IAssignmentService assignmentService,
              ILogger<RequestService> logger)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
            _notificationService = notificationService;
            _sessionService = sessionService;
            _assignmentService = assignmentService;
            _logger = logger;
        }

        protected override IEntityRepository<Request> GetRepository()
            => UnitOfWork.RequestRepository;

        public async Task<PagedResult<RequestBM>> GetPagedFilteredAsync(
            RequestFilterBM filter,
            int pageNumber,
            int pageSize)
        {
            if (pageNumber <= 0) pageNumber = 1;
            if (pageSize <= 0) pageSize = 10;

            var repoFilter = new Request
            {
                RequestId = filter.RequestId ?? 0,
                ProgramCoordinatorId = filter.ProgramCoordinatorId,
                SubjectId = filter.SubjectId,
                CourseId = filter.CourseId,
                EventId = filter.EventId,
                RequestCode = filter.RequestCode ?? string.Empty,
                RequestName = filter.RequestName ?? string.Empty,
                CustomerName = filter.CustomerName ?? string.Empty,
                Reason = filter.Reason ?? string.Empty,
                ApprovedAt = filter.ApprovedAt,
                ApprovedByMemberId = filter.ApprovedByMemberId,
                CreatedAt = filter.CreatedAt,
                UpdatedAt = filter.UpdatedAt
            };

            var parsedStatuses = new List<short>();
            if (filter.Statuses != null && filter.Statuses.Any())
            {
                foreach (var s in filter.Statuses)
                {
                    if (short.TryParse(s, out var numberStatus) && Enum.IsDefined(typeof(RequestStatus), numberStatus))
                    {
                        parsedStatuses.Add(numberStatus);
                    }
                    else if (Enum.TryParse<RequestStatus>(s, true, out var enumStatus))
                    {
                        parsedStatuses.Add((short)enumStatus);
                    }
                }
            }

            var parsedSessionStatuses = new List<short>();
            if (filter.SessionStatuses != null && filter.SessionStatuses.Any())
            {
                foreach (var s in filter.SessionStatuses)
                {
                    if (short.TryParse(s, out var numberStatus) && Enum.IsDefined(typeof(SessionStatus), numberStatus))
                    {
                        parsedSessionStatuses.Add(numberStatus);
                    }
                    else if (Enum.TryParse<SessionStatus>(s, true, out var enumStatus))
                    {
                        parsedSessionStatuses.Add((short)enumStatus);
                    }
                }
            }

            var parsedAssignmentStatuses = new List<short>();
            if (filter.AssignmentStatuses != null && filter.AssignmentStatuses.Any())
            {
                foreach (var s in filter.AssignmentStatuses)
                {
                    if (string.IsNullOrWhiteSpace(s))
                        continue;
                    if (short.TryParse(s.Trim(), out var numberStatus) && Enum.IsDefined(typeof(AssignmentStatus), numberStatus))
                    {
                        parsedAssignmentStatuses.Add(numberStatus);
                    }
                    else if (Enum.TryParse<AssignmentStatus>(s.Trim(), true, out var enumStatus))
                    {
                        parsedAssignmentStatuses.Add((short)enumStatus);
                    }
                }
            }

            var (entities, total) = await UnitOfWork.RequestRepository.GetPagedWithDetailsAsync(
                repoFilter,
                filter.IsCourseOrSubjectRequest,
                parsedStatuses,
                parsedSessionStatuses.Count > 0 ? parsedSessionStatuses : null,
                parsedAssignmentStatuses.Count > 0 ? parsedAssignmentStatuses : null,
                filter.TeamId,
                filter.ParticipatingMemberId,
                filter.IsMissingTaskReportForSessionsByMember,
                filter.MissingTaskReportMemberId,
                filter.IsAssignmentApprovalNeeded,
                filter.IsNeedingStaffAssignment,
                filter.AssignedByMemberIdForFilter,
                filter.StartAt,
                filter.EndAt,
                pageNumber,
                pageSize,
                filter.RequestTypes);

            var items = _mapper.Map<IReadOnlyList<RequestBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<RequestBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }

        /// <summary>
        /// Sinh RequestCode dạng YC-{S|C|E}-{refCode}-{6 số ngẫu nhiên}.
        /// Dùng random + kiểm tra trùng (AnyAsync), tránh COUNT(*) để tăng tốc.
        /// </summary>
        /// <summary>
        /// Generate RequestCode in format: {S|C|E}-{refCode}-{6-digit random}.
        /// Uses random + uniqueness check (AnyAsync) to avoid COUNT(*) for performance.
        /// 
        /// S = Subject
        /// C = Course
        /// E = Event
        /// </summary>
        private async Task<string> GenerateRequestCodeAsync(RequestBM model)
        {
            string typePrefix;
            string refCode;

            if (model.SubjectId.HasValue)
            {
                typePrefix = "S";
                var subject = await UnitOfWork.SubjectRepository
                    .GetByIdAsync(model.SubjectId.Value);
                refCode = subject?.SubjectCode ?? model.SubjectId.ToString();
            }
            else if (model.CourseId.HasValue)
            {
                typePrefix = "C";
                var course = await UnitOfWork.CourseRepository
                    .GetByIdAsync(model.CourseId.Value);
                refCode = course?.CourseCode ?? model.CourseId.ToString();
            }
            else if (model.EventId.HasValue)
            {
                typePrefix = "E";
                var course = await UnitOfWork.EventRepository
                    .GetByIdAsync(model.EventId.Value);
                refCode = course?.EventCode ?? model.EventId.ToString();
            }
            else
            {
                typePrefix = "N/A";
                refCode = "N/A";
            }

            var prefix = $"{typePrefix}-{refCode}-";
            const int maxRetries = 5;

            for (var i = 0; i < maxRetries; i++)
            {
                var seq = Random.Shared.Next(100000, 1000000).ToString(); // 6 chữ số, thread-safe
                var code = prefix + seq;

                var exists = await UnitOfWork.RequestRepository.ExistsCodeAsync(code);

                if (!exists)
                    return code;
            }

            // Fallback hiếm khi xảy ra: dùng count theo prefix
            var count = await UnitOfWork.RequestRepository.CountByCodePrefixAsync(prefix);
            return prefix + (count + 1).ToString("D6");
        }

        private async Task ValidateRequestBusinessRulesForCreateOrUpdateAsync(RequestBM model)
        {
            model.RequestName = model.RequestName?.Trim();
            model.CustomerName = model.CustomerName?.Trim();
            model.Note = model.Note?.Trim();

            if (model.SubjectId.HasValue && model.SubjectId.Value <= 0)
                throw new ArgumentException("Id môn học không hợp lệ.");
            if (model.CourseId.HasValue && model.CourseId.Value <= 0)
                throw new ArgumentException("Id chương trình học không hợp lệ.");
            if (model.EventId.HasValue && model.EventId.Value <= 0)
                throw new ArgumentException("Id sự kiện không hợp lệ.");

            var typeCount = (model.SubjectId.HasValue ? 1 : 0)
                + (model.CourseId.HasValue ? 1 : 0)
                + (model.EventId.HasValue ? 1 : 0);

            if (typeCount == 0)
                throw new ArgumentException("Phải chọn đúng một trong: Môn học, Chương trình học hoặc Sự kiện.");
            if (typeCount > 1)
                throw new ArgumentException("Chỉ được chọn một trong: Môn học, Chương trình học hoặc Sự kiện, không chọn nhiều loại cùng lúc.");

            if (!model.ProgramCoordinatorId.HasValue || model.ProgramCoordinatorId <= 0)
                throw new ArgumentException("ProgramCoordinatorId (người tạo yêu cầu) là bắt buộc và phải hợp lệ.");

            var programCoordinator = await UnitOfWork.MemberRepository
                .GetByIdAsync(model.ProgramCoordinatorId.Value);
            if (programCoordinator == null)
                throw new ResourceNotFoundException($"Member (Program Coordinator) với Id {model.ProgramCoordinatorId} không tồn tại.");

            if (model.Sessions == null || !model.Sessions.Any())
                throw new ArgumentException("Phải có ít nhất một buổi.");

            if (model.StartDate == default)
                throw new ArgumentException("Ngày bắt đầu là bắt buộc.");

            var nowVn = VietnamTimeHelper.Now();
            var todayVn = DateOnly.FromDateTime(nowVn);
            if (model.StartDate < todayVn)
                throw new ArgumentException("Ngày bắt đầu không được chọn trong quá khứ.");

            if (string.IsNullOrWhiteSpace(model.RequestName))
                throw new ArgumentException("Tên yêu cầu không được để trống.");
            if (model.RequestName.Length > 50)
                throw new ArgumentException("Tên yêu cầu không được vượt quá 50 ký tự.");

            if (string.IsNullOrWhiteSpace(model.CustomerName))
                throw new ArgumentException("Tên khách hàng không được để trống.");
            if (model.CustomerName.Length > 50)
                throw new ArgumentException("Tên khách hàng không được vượt quá 50 ký tự.");

            var seenSessionNos = new HashSet<int>();
            foreach (var s in model.Sessions)
            {
                // Normalize common FE behavior: 0 means "not provided"
                if (s.SubjectSessionId == 0) s.SubjectSessionId = null;
                if (s.EventSessionId == 0) s.EventSessionId = null;
                s.Location = s.Location?.Trim();

                if (s.SessionNo <= 0)
                    throw new ArgumentException("Số thứ tự buổi (SessionNo) không hợp lệ.");
                if (!seenSessionNos.Add(s.SessionNo))
                    throw new ArgumentException($"Buổi {s.SessionNo}: SessionNo bị trùng.");

                if (s.StartAt == default(DateTime))
                    throw new ArgumentException($"Buổi {s.SessionNo}: Giờ bắt đầu (StartAt) là bắt buộc.");
                if (s.EndAt == default(DateTime))
                    throw new ArgumentException($"Buổi {s.SessionNo}: Giờ kết thúc (EndAt) là bắt buộc.");

                if (s.EndAt <= s.StartAt)
                    throw new ArgumentException($"Buổi {s.SessionNo}: Giờ kết thúc phải sau giờ bắt đầu.");

                if (s.StartAt < nowVn)
                    throw new ArgumentException($"Buổi {s.SessionNo}: Giờ bắt đầu (StartAt) không được chọn trong quá khứ.");

                if (s.TeachersRequired.HasValue && s.TeachersRequired.Value < 0)
                    throw new ArgumentException($"Buổi {s.SessionNo}: Số giáo viên yêu cầu không được âm.");
                if (s.TasRequired.HasValue && s.TasRequired.Value < 0)
                    throw new ArgumentException($"Buổi {s.SessionNo}: Số sinh viên yêu cầu không được âm.");
                if ((s.TeachersRequired ?? 0) == 0 && (s.TasRequired ?? 0) == 0)
                    throw new ArgumentException($"Buổi {s.SessionNo}: Phải có ít nhất 1 giáo viên hoặc 1 sinh viên.");

                // Location required when offline; DB max length = 500
                if (!s.IsOnline.HasValue)
                    throw new ArgumentException($"Buổi {s.SessionNo}: Hình thức học (IsOnline) là bắt buộc.");

                if (s.IsOnline == false)
                {
                    if (string.IsNullOrWhiteSpace(s.Location))
                        throw new ArgumentException($"Buổi {s.SessionNo}: Địa điểm là bắt buộc khi không học online.");
                    if (s.Location.Length > 500)
                        throw new ArgumentException($"Buổi {s.SessionNo}: Địa điểm không được vượt quá 500 ký tự.");
                }
                else
                {
                    if (!string.IsNullOrWhiteSpace(s.Location) && s.Location.Length > 500)
                        throw new ArgumentException($"Buổi {s.SessionNo}: Địa điểm không được vượt quá 500 ký tự.");
                }

                // session link must match selected request type
                if (model.SubjectId.HasValue)
                {
                    if (!s.SubjectSessionId.HasValue || s.SubjectSessionId.Value <= 0)
                        throw new ArgumentException($"Buổi {s.SessionNo}: SubjectSessionId là bắt buộc.");
                    if (s.EventSessionId.HasValue)
                        throw new ArgumentException($"Buổi {s.SessionNo}: Không được nhập EventSessionId khi tạo yêu cầu theo môn học.");
                }
                else if (model.EventId.HasValue)
                {
                    if (!s.EventSessionId.HasValue || s.EventSessionId.Value <= 0)
                        throw new ArgumentException($"Buổi {s.SessionNo}: EventSessionId là bắt buộc.");
                    if (s.SubjectSessionId.HasValue)
                        throw new ArgumentException($"Buổi {s.SessionNo}: Không được nhập SubjectSessionId khi tạo yêu cầu theo sự kiện.");
                }
                else if (model.CourseId.HasValue)
                {
                    if (!s.SubjectSessionId.HasValue || s.SubjectSessionId.Value <= 0)
                        throw new ArgumentException($"Buổi {s.SessionNo}: SubjectSessionId là bắt buộc.");
                    if (s.EventSessionId.HasValue)
                        throw new ArgumentException($"Buổi {s.SessionNo}: Không được nhập EventSessionId khi tạo yêu cầu theo chương trình học.");
                }
            }

            // Validate số lượng buổi và duration theo Subject, Course hoặc Event
            if (model.SubjectId.HasValue)
            {
                var subject = await UnitOfWork.SubjectRepository
                    .GetByIdAsync(model.SubjectId.Value);
                if (subject == null)
                    throw new ResourceNotFoundException($"Môn học với Id {model.SubjectId} không tồn tại.");
                if (!subject.IsActive)
                    throw new ArgumentException($"Môn học với Id {model.SubjectId} đã bị vô hiệu hóa.");

                if (model.Sessions.Count != subject.NumberOfSession)
                    throw new ArgumentException(
                        $"Số lượng buổi phải bằng {subject.NumberOfSession} theo môn học đã chọn (hiện gửi {model.Sessions.Count} buổi).");

                var subjectSessions = await UnitOfWork.SubjectSessionRepository
                    .GetBySubjectOrderedAsync(model.SubjectId.Value);

                // Validate subjectSessionId must match exactly the configured sessions
                var expectedSubjectSessionIds = subjectSessions
                    .Select(ss => ss.SubjectSessionId)
                    .ToHashSet();

                var providedSubjectSessionIds = model.Sessions
                    .Select(s => s.SubjectSessionId)
                    .ToList();

                if (providedSubjectSessionIds.Any(x => !x.HasValue || x.Value <= 0))
                    throw new ArgumentException("SubjectSessionId là bắt buộc.");

                var providedSet = providedSubjectSessionIds
                    .Select(x => x!.Value)
                    .ToHashSet();

                if (providedSubjectSessionIds.Count != providedSet.Count)
                    throw new ArgumentException("Danh sách buổi học của môn không hợp lệ (trùng SubjectSessionId).");

                // missing / extra
                var missing = expectedSubjectSessionIds.Except(providedSet).ToList();
                if (missing.Count > 0)
                    throw new ArgumentException("Danh sách buổi học của môn không hợp lệ (thiếu buổi).");

                var extra = providedSet.Except(expectedSubjectSessionIds).ToList();
                if (extra.Count > 0)
                    throw new ArgumentException("Danh sách buổi học của môn không hợp lệ (sai buổi).");

                foreach (var s in model.Sessions)
                {
                    // Ensure SessionNo matches SubjectSessionId
                    var ss = subjectSessions.FirstOrDefault(x => x.SubjectSessionId == s.SubjectSessionId!.Value);
                    if (ss == null)
                        throw new ArgumentException($"Buổi {s.SessionNo}: SubjectSessionId không hợp lệ.");
                    if (ss.SessionNo != s.SessionNo)
                        throw new ArgumentException($"Buổi {s.SessionNo}: SessionNo không khớp với SubjectSessionId.");

                    var expectedDuration = subjectSessions
                        .FirstOrDefault(ss => ss.SessionNo == s.SessionNo)?.Duration
                        ?? subject.Duration;
                    var actualDuration = s.EndAt - s.StartAt;
                    var diffMinutes = Math.Abs((actualDuration - expectedDuration).TotalMinutes);
                    if (diffMinutes > 1)
                        throw new ArgumentException(
                            $"Buổi {s.SessionNo}: Thời lượng buổi (từ {s.StartAt:HH:mm} đến {s.EndAt:HH:mm}) không đúng với môn học. Thời lượng theo cấu hình: {expectedDuration.TotalMinutes:F0} phút.");
                }
            }
            else if (model.CourseId.HasValue)
            {
                var course = await UnitOfWork.CourseRepository
                    .GetByIdAsync(model.CourseId.Value);
                if (course == null)
                    throw new ResourceNotFoundException($"Chương trình học với Id {model.CourseId} không tồn tại.");
                if (!course.IsActive)
                    throw new ArgumentException($"Chương trình học với Id {model.CourseId} đã bị vô hiệu hóa.");

                // Course = nhiều Subject. Validate dựa trên SubjectSessionIds thuộc course.
                var subjectIds = await UnitOfWork.CourseSubjectRepository
                    .GetActiveSubjectIdsByCourseIdAsync(model.CourseId.Value);

                if (subjectIds == null || subjectIds.Count == 0)
                    throw new ArgumentException("Chương trình học chưa có môn học nào.");

                var expectedSessions = new List<SubjectSession>();
                foreach (var sid in subjectIds)
                {
                    var ss = await UnitOfWork.SubjectSessionRepository.GetBySubjectOrderedAsync(sid);
                    if (ss != null && ss.Count > 0)
                        expectedSessions.AddRange(ss);
                }

                var expectedSubjectSessionIds = expectedSessions
                    .Select(x => x.SubjectSessionId)
                    .ToHashSet();

                if (expectedSubjectSessionIds.Count == 0)
                    throw new ArgumentException("Chương trình học chưa có buổi học nào.");

                // provided set
                var providedSubjectSessionIds = model.Sessions.Select(s => s.SubjectSessionId).ToList();
                if (providedSubjectSessionIds.Any(x => !x.HasValue || x.Value <= 0))
                    throw new ArgumentException("SubjectSessionId là bắt buộc.");

                var providedSet = providedSubjectSessionIds.Select(x => x!.Value).ToHashSet();

                if (providedSubjectSessionIds.Count != providedSet.Count)
                    throw new ArgumentException("Danh sách buổi học của chương trình học không hợp lệ (trùng SubjectSessionId).");

                var missing = expectedSubjectSessionIds.Except(providedSet).ToList();
                if (missing.Count > 0)
                    throw new ArgumentException("Danh sách buổi học của chương trình học không hợp lệ (thiếu buổi).");

                var extra = providedSet.Except(expectedSubjectSessionIds).ToList();
                if (extra.Count > 0)
                    throw new ArgumentException("Danh sách buổi học của chương trình học không hợp lệ (sai buổi).");

                // Keep existing count rule (DB/course view), but now it must align with expected set
                if (model.Sessions.Count != course.NumberOfSession)
                    throw new ArgumentException(
                        $"Số lượng buổi phải bằng {course.NumberOfSession} theo chương trình học đã chọn (hiện gửi {model.Sessions.Count} buổi).");

                // Validate duration per session using the SubjectSession config matched by SubjectSessionId
                foreach (var s in model.Sessions)
                {
                    var ss = expectedSessions.FirstOrDefault(x => x.SubjectSessionId == s.SubjectSessionId!.Value);
                    if (ss == null)
                        throw new ArgumentException($"Buổi {s.SessionNo}: SubjectSessionId không hợp lệ.");

                    var expectedDuration = ss.Duration ?? course.Duration;
                    var actualDuration = s.EndAt - s.StartAt;
                    var diffMinutes = Math.Abs((actualDuration - expectedDuration).TotalMinutes);
                    if (diffMinutes > 1)
                        throw new ArgumentException(
                            $"Buổi {s.SessionNo}: Thời lượng buổi (từ {s.StartAt:HH:mm} đến {s.EndAt:HH:mm}) không đúng với chương trình học. Thời lượng theo cấu hình: {expectedDuration.TotalMinutes:F0} phút.");
                }
            }
            else if (model.EventId.HasValue)
            {
                var ev = await UnitOfWork.EventRepository
                    .GetByIdAsync(model.EventId.Value);
                if (ev == null)
                    throw new ResourceNotFoundException($"Sự kiện với Id {model.EventId} không tồn tại.");
                if (!ev.IsActive)
                    throw new ArgumentException($"Sự kiện với Id {model.EventId} đã bị vô hiệu hóa.");

                if (model.Sessions.Count != ev.NumberOfSession)
                    throw new ArgumentException(
                        $"Số lượng buổi phải bằng {ev.NumberOfSession} theo sự kiện đã chọn (hiện gửi {model.Sessions.Count} buổi).");

                var eventSessions = await UnitOfWork.EventSessionRepository
                    .GetByEventOrderedAsync(model.EventId.Value);

                // Validate eventSessionId must match exactly the configured sessions
                var expectedEventSessionIds = eventSessions
                    .Select(es => es.EventSessionId)
                    .ToHashSet();

                var providedEventSessionIds = model.Sessions
                    .Select(s => s.EventSessionId)
                    .ToList();

                if (providedEventSessionIds.Any(x => !x.HasValue || x.Value <= 0))
                    throw new ArgumentException("EventSessionId là bắt buộc.");

                var providedSet = providedEventSessionIds
                    .Select(x => x!.Value)
                    .ToHashSet();

                if (providedEventSessionIds.Count != providedSet.Count)
                    throw new ArgumentException("Danh sách buổi của sự kiện không hợp lệ (trùng EventSessionId).");

                var missing = expectedEventSessionIds.Except(providedSet).ToList();
                if (missing.Count > 0)
                    throw new ArgumentException("Danh sách buổi của sự kiện không hợp lệ (thiếu buổi).");

                var extra = providedSet.Except(expectedEventSessionIds).ToList();
                if (extra.Count > 0)
                    throw new ArgumentException("Danh sách buổi của sự kiện không hợp lệ (sai buổi).");

                foreach (var s in model.Sessions)
                {
                    // Ensure SessionNo matches EventSessionId
                    var es = eventSessions.FirstOrDefault(x => x.EventSessionId == s.EventSessionId!.Value);
                    if (es == null)
                        throw new ArgumentException($"Buổi {s.SessionNo}: EventSessionId không hợp lệ.");
                    if (es.SessionNo != s.SessionNo)
                        throw new ArgumentException($"Buổi {s.SessionNo}: SessionNo không khớp với EventSessionId.");

                    var expectedDuration = eventSessions
                        .FirstOrDefault(es => es.SessionNo == s.SessionNo)?.Duration
                        ?? ev.Duration;
                    var actualDuration = s.EndAt - s.StartAt;
                    var diffMinutes = Math.Abs((actualDuration - expectedDuration).TotalMinutes);
                    if (diffMinutes > 1)
                        throw new ArgumentException(
                            $"Buổi {s.SessionNo}: Thời lượng buổi (từ {s.StartAt:HH:mm} đến {s.EndAt:HH:mm}) không đúng với sự kiện. Thời lượng theo cấu hình: {expectedDuration.TotalMinutes:F0} phút.");
                }
            }
        }

        public override async Task<RequestBM> CreateAsync(RequestBM model)
        {
            await ValidateRequestBusinessRulesForCreateOrUpdateAsync(model);

            // Attachments hiện được upload qua API riêng (multipart) để backend đẩy lên Cloudinary
            // rồi mới lưu FileUrl xuống DB. Vì vậy CreateRequest không còn tạo attachment tại đây.

            var entity = _mapper.Map<Request>(model);
            entity.Status = (short)RequestStatus.Pending;
            entity.RequestCode = await GenerateRequestCodeAsync(model);
            entity.SessionsRequired = model.Sessions.Count;
            entity.Sessions = new List<Session>();

            foreach (var s in model.Sessions)
            {
                entity.Sessions.Add(new Session
                {
                    SessionNo = s.SessionNo,
                    StartAt = s.StartAt,
                    EndAt = s.EndAt,
                    Notes = s.Notes,
                    Status = (short)SessionStatus.Pending,
                    SubjectSessionId = s.SubjectSessionId,
                    EventSessionId = s.EventSessionId,
                    TeachersRequired = s.TeachersRequired ?? 0,
                    TasRequired = s.TasRequired ?? 0,
                    Location = s.Location,
                    IsOnline = s.IsOnline,
                    BorrowingId = null,
                    ReservationId = null
                });
            }

            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                await UnitOfWork.RequestRepository.AddAsync(entity);
                await UnitOfWork.SaveChangesAsync();

                // ===== AUDIT LOG =====
                var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(model.ProgramCoordinatorId.Value);
                var actorName = member?.FullName ?? "Unknown";

                // Xác định loại request
                string requestType = model.SubjectId.HasValue ? "Subject"
                    : model.CourseId.HasValue ? "Course"
                    : "Event";

                // 1. Log Request
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Request,
                    "CREATE_REQUEST",
                    $"{actorName} đã tạo request Code: \"{entity.RequestCode}\" (Type: {requestType}, Sessions: {entity.SessionsRequired})",
                    entity.RequestId
                );

                // 2. Log từng session
                foreach (var s in entity.Sessions)
                {
                    await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                        member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                        (short)AuditEntityType.Session,
                        "CREATE_SESSION",
                        $"{actorName} đã tạo session \"Buổi {s.SessionNo}\" (Time: {s.StartAt:HH:mm} - {s.EndAt:HH:mm}, Location: {s.Location}) cho request {entity.RequestCode}(Id: {entity.RequestId})",
                        s.SessionId
                    );
                }
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            try
            {
                var managers = await UnitOfWork.MemberRepository
                    .GetMembersByRoleAsync((short)StaffRole.Manager);

                var managerIds = managers
                    .Select(m => m.MemberId)
                    .ToList();
                if (managerIds.Any())
                {
                    await _notificationService.SendPushToMembersAsync(
                        memberIds: managerIds,
                        type: "REQUEST",
                        title: "Yêu cầu mới cần duyệt",
                        message: $"Yêu cầu {entity.RequestCode} ({entity.SessionsRequired} buổi) vừa được tạo và đang chờ bạn duyệt."
                    );
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,"Failed to send notification for RequestCode: {RequestCode}", entity.RequestCode );
            }
            return await GetByIdAsync(entity.RequestId, includeDetails: true);
        }

        public async Task<RequestBM?> CancelAsync(long id, long memberId, string? reason = null)
        {
            var request = await UnitOfWork.RequestRepository
                .GetByIdWithSessionsAsync(id);
            if (id <= 0)
                throw new ArgumentException("Mã yêu cầu không hợp lệ");
            if (request == null)
                throw new NotFoundException("Không tìm thấy yêu cầu này");
           

            if (memberId <= 0)
                throw new ArgumentException("Mã thành viên không hợp lệ");
           
            var now = VietnamTimeHelper.Now();
            var hasStartedSession = request.Sessions.Any(s =>
                s.Status == (short)SessionStatus.Ongoing ||
                s.Status == (short)SessionStatus.Completed
            );
            if (request.Status != (short)RequestStatus.Assigning &&  request.Status != (short)RequestStatus.Published && request.Status != (short)RequestStatus.Approved)
            {
                throw new ArgumentException("Chỉ có thể huỷ yêu cầu khi đang ở trạng thái Đã duyệt, Chờ duyệt phân công, Đã công bố.");
            }
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Lý do hủy là bắt buộc và không được để trống");
            if (reason.Length > 255)
                throw new ArgumentException("Lý do hủy vượt quá ký tự cho phép (255 ký tự)");

            // Lưu trạng thái ban đầu của request để dùng cho notification logic
            var originalRequestStatus = request.Status;

            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
            if (member == null)
                throw new ArgumentException("Thành viên không tồn tại");
            var actorName = member?.FullName ?? "Unknown";
           
            try
            {   
                var sessionsToCancel = request.Sessions
                    .Where(s => s.StartAt > now)
                    .ToList();

                if (!sessionsToCancel.Any())
                {
                    throw new ArgumentException("Không có buổi nào chưa diễn ra để huỷ.");
                }

                // Lưu danh sách assignments đã được cancel (để dùng cho notification)
                // Lưu cả status ban đầu để biết assignment Approved hay Pending
                var cancelledAssignments = new List<(Assignment assignment, short originalStatus)>();

                foreach (var session in sessionsToCancel)
                {
                    // bỏ qua nếu đã cancel rồi
                    if (session.Status == (short)SessionStatus.Cancelled)
                        continue;

                    // check status hợp lệ
                    string sessionTypeName;
                    if (session.SubjectSessionId != null)
                        sessionTypeName = "Buổi học";
                    else if (session.EventSessionId != null)
                        sessionTypeName = "Buổi sự kiện";
                    else
                        sessionTypeName = "Buổi"; // phòng trường hợp lạ

                    if (session.Status != (short)SessionStatus.Assigning &&
                        session.Status != (short)SessionStatus.Assigned &&
                        session.Status != (short)SessionStatus.Approved
                        && session.Status != (short)SessionStatus.AssignmentRejected)
                    {
                        throw new ArgumentException($"{sessionTypeName} thứ {session.EventSession} không hợp lệ để huỷ");
                    }

                    // cancel session
                    session.Status = (short)SessionStatus.Cancelled;

                    await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                        member.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                        (short)AuditEntityType.Session,
                        "CANCEL_SESSION",
                        $"{actorName} đã cancel session \"Buổi {session.SessionNo}\" do request bị huỷ (Request: {request.RequestCode})",
                        session.SessionId
                    );
                    if (session.Assignments != null)
                    {
                        // cancel assignments
                        foreach (var assignment in session.Assignments)
                        {
                            // chỉ xử lý assignment còn hiệu lực
                            if (assignment.Status != (short)AssignmentStatus.Pending &&
                                assignment.Status != (short)AssignmentStatus.Approved)
                                continue;

                            // Lưu assignment VÀ status ban đầu trước khi cancel (để dùng cho notification)
                            cancelledAssignments.Add((assignment, assignment.Status));

                            assignment.Status = (short)AssignmentStatus.Cancelled;

                            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                                member.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                                (short)AuditEntityType.Assignment,
                                "CANCEL_ASSIGNMENT",
                                $"{actorName} đã huỷ phân công (AssignmentId: {assignment.AssignmentId}) do session \"Buổi {session.SessionNo}\" bị huỷ (Request: {session.Request?.RequestCode})",
                                assignment.AssignmentId
                            );
                        }
                    }

                    // cancel reservation
                    if (session.Reservation?.EquipmentReservations != null)
                    {
                        foreach (var equipment in session.Reservation.EquipmentReservations)
                        {
                            equipment.IsTemporarilyCancelled = true;

                            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                                member.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                                (short)AuditEntityType.Reservation,
                                "CANCEL_RESERVATION",
                                $"{actorName} đã huỷ lịch đơn yêu cầu thiết bị (Equipment Code: {equipment.Equipment.EquipmentCode}) do session \"Buổi {session.SessionNo}\" bị huỷ (Request: {session.Request?.RequestCode})",
                                equipment.ReservationId
                            );
                        }
                    }

                    // delete attendance
                    var attendances = await UnitOfWork.AttendanceRepository
                        .GetBySessionIdAsync(session.SessionId);

                    if (attendances.Any())
                    {
                        UnitOfWork.AttendanceRepository.DeleteRange(attendances);
                    }
                }

                // cancel request
                if (hasStartedSession)
                {
                    request.Status = (short)RequestStatus.Completed;

                }
                else
                {
                    request.Status = (short)RequestStatus.Cancelled;
                   
                }
                request.UpdatedAt = now;
                request.Reason = reason;
                await UnitOfWork.SaveChangesAsync();

                // log request
                var action = request.Status == (short)RequestStatus.Completed
                  ? "COMPLETE_REQUEST"
                  : "CANCEL_REQUEST";

                var description = request.Status == (short)RequestStatus.Completed
                    ? $"{actorName} đã hoàn thành yêu cầu \"{request.RequestCode}\" (Id: {request.RequestId}) do yêu cầu đã bị hủy"
                    : $"{actorName} đã hủy yêu cầu \"{request.RequestCode}\" (Id: {request.RequestId}) và toàn bộ buổi chưa diễn ra";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    member.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Request,
                    action,
                    description,
                    request.RequestId
                );
                await UnitOfWork.SaveChangesAsync();


                var notifyIds = new HashSet<long>();

                // 1. Người tạo request
                if (request.ProgramCoordinatorId.HasValue)
                    notifyIds.Add(request.ProgramCoordinatorId.Value);

                // 2. Assignments đã bị cancel (chỉ những người thực sự tham gia)
                foreach (var (assignment, originalStatus) in cancelledAssignments)
                {
                    // Luôn thông báo cho người phân công (vì họ đã tham gia vào việc phân công)
                    if (assignment.AssignedByMemberId.HasValue)
                        notifyIds.Add(assignment.AssignedByMemberId.Value);

                    // Chỉ thông báo cho staff khi:
                    // - Request ban đầu đã Published (đã công bố cho staff)
                    // - VÀ Assignment ban đầu đã Approved (staff đã được duyệt chính thức tham gia)
                    // Không notify assignments Pending (chưa được duyệt)
                    if (assignment.StaffMemberId.HasValue &&
                        originalRequestStatus == (short)RequestStatus.Published &&
                        originalStatus == (short)AssignmentStatus.Approved)
                    {
                        notifyIds.Add(assignment.StaffMemberId.Value);
                    }
                }

                // 3. Reservations
                foreach (var session in sessionsToCancel)
                {
                    if (session.Reservation?.CreatedByMemberId != null)
                    {
                        notifyIds.Add(session.Reservation.CreatedByMemberId.Value);
                    }
                }

                // 4. Managers
                var managers = await UnitOfWork.MemberRepository
                    .GetMembersByRoleAsync((short)StaffRole.Manager);

                foreach (var manager in managers)
                {
                    notifyIds.Add(manager.MemberId);
                }

                // Loại bỏ người thực hiện cancel
                //notifyIds.Remove(memberId);

                await transaction.CommitAsync();

                // ===== SEND NOTIFICATION =====
                // Gửi notification SAU KHI commit transaction
                // Nếu notification fail → không ảnh hưởng đến việc cancel request
                if (notifyIds.Any())
                {
                    try
                    {
                        string title;
                        string message;

                        string sessionTypePlural = request.SubjectId.HasValue
                            ? "buổi học"
                            : request.EventId.HasValue
                                ? "buổi sự kiện"
                                : "buổi";

                        if (request.Status == (short)RequestStatus.Cancelled)
                        {
                            title = "Yêu cầu đã bị huỷ";

                            message = $"Yêu cầu {request.RequestCode} đã bị huỷ bởi {actorName}. " +
                                      $"Toàn bộ các {sessionTypePlural} chưa diễn ra, phân công nhân sự và đơn yêu cầu thiết bị liên quan đã được huỷ. " +
                                      $"Vui lòng kiểm tra lại các nhiệm vụ, lịch làm việc hoặc tài nguyên bạn phụ trách!";
                        }
                        else // Completed
                        {
                            title = "Yêu cầu đã hoàn thành";

                            message = $"Yêu cầu {request.RequestCode} đã hoàn thành. " +
                                      $"Các buổi còn lại đã được huỷ. Vui lòng kiểm tra lại thông tin!";
                        }

                        await _notificationService.SendPushToMembersAsync(
                            memberIds: notifyIds.ToList(),
                            type: "REQUEST",
                            title: title,
                            message: message
                        );
                    }
                    catch (Exception ex)
                    {
                        // Log lỗi nhưng không throw để không ảnh hưởng response
                        // Request đã được cancel thành công
                        _logger.LogError(ex, "Failed to send cancel notification for RequestId: {RequestId}", request.RequestId);
                    }
                }

                return _mapper.Map<RequestBM>(request);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public override async Task<RequestBM> UpdateAsync(long id, RequestBM model)
        {
            if (id <= 0)
                throw new ArgumentException("Id yêu cầu không hợp lệ.");

            var entity = await UnitOfWork.RequestRepository
                .GetForUpdateAsync(id);

            if (entity == null)
                return null;

            var allowedStatuses = new[] { (short)RequestStatus.Pending, (short)RequestStatus.Rejected };
            if (!allowedStatuses.Contains(entity.Status))
                throw new ArgumentException(
                    "Chỉ có thể chỉnh sửa yêu cầu đang ở trạng thái Chờ duyệt hoặc Từ chối.");

            await ValidateRequestBusinessRulesForCreateOrUpdateAsync(model);

            // Attachment không cập nhật qua Update request — dùng API attachments (POST/PUT).

            // Cập nhật các trường Request (không đổi RequestCode)
            entity.ProgramCoordinatorId = model.ProgramCoordinatorId;
            entity.SubjectId = model.SubjectId;
            entity.CourseId = model.CourseId;
            entity.EventId = model.EventId;
            entity.StartDate = model.StartDate;
            entity.IsContinuous = model.IsContinuous;
            entity.RequestName = model.RequestName ?? string.Empty;
            entity.CustomerName = model.CustomerName ?? string.Empty;
            entity.Note = model.Note;
            entity.SessionsRequired = model.Sessions.Count;
            entity.Status = (short)RequestStatus.Pending;
            entity.ApprovedAt = null;
            entity.ApprovedByMemberId = null;
            entity.UpdatedAt = VietnamTimeHelper.Now();

            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                foreach (var session in entity.Sessions?.ToList() ?? new List<Session>())
                {
                    if (session.TeamSessions != null)
                    {
                        foreach (var ts in session.TeamSessions.ToList())
                        {
                            UnitOfWork.TeamSessionRepository.Delete(ts);
                        }
                    }

                    if (session.Assignments != null)
                    {
                        foreach (var assignment in session.Assignments.ToList())
                        {
                            UnitOfWork.AssignmentRepository.Delete(assignment);
                        }
                    }

                    if (session.Attendances != null)
                    {
                        foreach (var attendance in session.Attendances.ToList())
                        {
                            UnitOfWork.AttendanceRepository.Delete(attendance);
                        }
                    }

                    if (session.Contracts != null)
                    {
                        foreach (var contract in session.Contracts.ToList())
                        {
                            UnitOfWork.ContractRepository.Delete(contract);
                        }
                    }

                    if (session.TaskReports != null)
                    {
                        foreach (var taskReport in session.TaskReports.ToList())
                        {
                            UnitOfWork.TaskReportRepository.Delete(taskReport);
                        }
                    }

                    UnitOfWork.SessionRepository.Delete(session);
                }

                foreach (var s in model.Sessions)
                {
                    entity.Sessions.Add(new Session
                    {
                        RequestId = entity.RequestId,
                        SessionNo = s.SessionNo,
                        StartAt = s.StartAt,
                        EndAt = s.EndAt,
                        Notes = s.Notes,
                        Status = (short)SessionStatus.Pending,
                        SubjectSessionId = s.SubjectSessionId,
                        EventSessionId = s.EventSessionId,
                        TeachersRequired = s.TeachersRequired ?? 0,
                        TasRequired = s.TasRequired ?? 0,
                        Location = s.Location,
                        IsOnline = s.IsOnline,
                        BorrowingId = s.BorrowingId,
                        ReservationId = s.ReservationId
                    });
                }

                UnitOfWork.RequestRepository.Update(entity);
                await UnitOfWork.SaveChangesAsync();

                var coordinator = await UnitOfWork.MemberRepository.GetByIdAsync(model.ProgramCoordinatorId.Value);

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    coordinator.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Request,
                    "UPDATE_REQUEST",
                    $"Program Coordinator {coordinator.FullName} đã cập nhật request {entity.RequestCode} (RequestId: {entity.RequestId}). " +
                    $"Đã cập nhật {model.Sessions.Count} buổi. Request được reset về Pending để duyệt lại.",
                    entity.RequestId
                );

                await UnitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();

                // ===== NOTIFICATION =====
                // Gửi SAU KHI commit transaction để không bị rollback nếu notification fail
                var managers = await UnitOfWork.MemberRepository.GetMembersByRoleAsync((short)StaffRole.Manager);
                var managerIds = managers
                    .Select(m => m.MemberId)
                    .Distinct()
                    .ToList();

                if (managerIds.Any())
                {
                    try
                    {
                        await _notificationService.SendPushToMembersAsync(
                            memberIds: managerIds,
                            type: "REQUEST",
                            title: "Yêu cầu cần duyệt lại",
                            message: $"Yêu cầu {entity.RequestCode} đã được cập nhật và cần được duyệt lại."
                        );
                    }
                    catch (Exception ex)
                    {
                        // Log lỗi nhưng không throw để không ảnh hưởng response
                        _logger.LogError(ex, "Failed to send update notification for RequestId: {RequestId}", entity.RequestId);
                    }
                }

                return await GetByIdAsync(entity.RequestId, includeDetails: true);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<RequestBM?> ApproveAsync(long id, long? approvedByMemberId = null)
        {
            if (id <= 0)
                throw new ArgumentException("Mã yêu cầu không hợp lệ");

            var entity = await UnitOfWork.RequestRepository.GetForApprovalAsync(id);
            if (entity == null)
                throw new NotFoundException("Không tìm thấy yêu cầu này");
            if (entity.Status != (short)RequestStatus.Pending)
                throw new ArgumentException("Chỉ có thể duyệt yêu cầu đang ở trạng thái Chờ duyệt.");

            Member? manager = null;
            if (approvedByMemberId.HasValue)
            {
                manager = await UnitOfWork.MemberRepository.GetByIdAsync(approvedByMemberId.Value);
                if (manager == null)
                    throw new ArgumentException($"Member với Id {approvedByMemberId} không tồn tại.");
            }

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                // Cập nhật trạng thái request
                entity.Status = (short)RequestStatus.Approved;
                entity.ApprovedAt = VietnamTimeHelper.Now();
                entity.ApprovedByMemberId = approvedByMemberId;
                entity.UpdatedAt = VietnamTimeHelper.Now();

                // Cập nhật trạng thái session khi duyệt request
                foreach (var session in entity.Sessions ?? Enumerable.Empty<Session>())
                {
                    session.Status = (short)SessionStatus.Approved;
                }

                // Tạo đủ Assignment Teacher rỗng theo TeachersRequired (giống logic TA ở PrepareTeamAssignments)
                foreach (var session in entity.Sessions ?? Enumerable.Empty<Session>())
                {
                    var teachersRequired = session.TeachersRequired ?? 0;
                    if (teachersRequired <= 0)
                        continue; // Session không cần Teacher → bỏ qua, không tạo assignment

                    var existingTeacherCount = session.Assignments?
                        .Count(a => a.StaffRole == StaffRole.Teacher.ToString()) ?? 0;

                    for (var i = existingTeacherCount; i < teachersRequired; i++)
                    {
                        await UnitOfWork.AssignmentRepository.AddAsync(new Assignment
                        {
                            SessionId = session.SessionId,
                            StaffRole = StaffRole.Teacher.ToString(),
                            Status = (short)AssignmentStatus.Pending,
                            AssignedByMemberId = approvedByMemberId
                        });
                    }
                }

                UnitOfWork.RequestRepository.Update(entity);
                await UnitOfWork.SaveChangesAsync();

                // Audit log
                if (manager != null)
                {
                    await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                        manager.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                        (short)AuditEntityType.Request,
                        "APPROVE_REQUEST",
                        $"Manager {manager.FullName} đã duyệt request {entity.RequestCode} (RequestId: {entity.RequestId}).",
                        entity.RequestId
                    );
                    await UnitOfWork.SaveChangesAsync();
                }

                await transaction.CommitAsync();

                // Thông báo cho Program Coordinator
                // Gửi SAU KHI commit transaction để không bị rollback nếu notification fail
                if (entity.ProgramCoordinatorId.HasValue)
                {
                    try
                    {
                        string sessionTypePlural = entity.SubjectId.HasValue
                            ? "buổi học"
                            : entity.EventId.HasValue ? "buổi sự kiện" : "buổi";

                        await _notificationService.SendPushToMembersAsync(
                            memberIds: new List<long> { entity.ProgramCoordinatorId.Value },
                            type: "REQUEST",
                            title: "Yêu cầu đã được duyệt",
                            message: $"Yêu cầu {entity.RequestCode} đã được duyệt. Các {sessionTypePlural} đã sẵn sàng để phân công."
                        );
                    }
                    catch (Exception ex)
                    {
                        // Log lỗi nhưng không throw để không ảnh hưởng response
                        _logger.LogError(ex, "Failed to send approval notification for RequestId: {RequestId}", entity.RequestId);
                    }
                }

                return _mapper.Map<RequestBM>(entity);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<RequestApprovalWarningBM?> CheckApprovalWarningsAsync(long id)
        {
            if (id <= 0)
                throw new ArgumentException("Mã yêu cầu không hợp lệ");

            var entity = await UnitOfWork.RequestRepository.GetForApprovalAsync(id);
            if (entity == null)
                throw new NotFoundException("Không tìm thấy yêu cầu này");
            if (entity.Status != (short)RequestStatus.Pending)
                throw new ArgumentException("Chỉ có thể kiểm tra cảnh báo cho yêu cầu đang ở trạng thái Chờ duyệt.");

            var sessionWarnings = new List<SessionStaffWarningBM>();
            
            // Sắp xếp sessions theo thời gian để xử lý tuần tự
            var sortedSessions = (entity.Sessions ?? Enumerable.Empty<Session>())
                .OrderBy(s => s.StartAt)
                .ToList();

            // Lấy tất cả teachers và teams
            var totalTeachers = (await UnitOfWork.MemberRepository.GetMembersWithSkillsByRoleAsync((long)StaffRole.Teacher))?.Count() ?? 0;
            var allTeams = (await UnitOfWork.TeamRepository.GetTeamsWithMembersAndSkillsAsync(null)).ToList();

            // Track allocation trong request này
            var allocatedTeachersInRequest = new Dictionary<long, List<(DateTime start, DateTime end)>>();
            var allocatedTasByTeamInRequest = new Dictionary<long, List<(DateTime start, DateTime end, int count)>>();

            // Duyệt qua từng session để tính toán khả năng đáp ứng
            foreach (var session in sortedSessions)
            {
                var teachersRequired = session.TeachersRequired ?? 0;
                var tasRequired = session.TasRequired ?? 0;

                // Lấy topics của session hiện tại
                var currentTopicIds = await GetSessionTopicIdsAsync(session);

                // ===== TÍNH TEACHERS AVAILABLE =====
                var availableTeacherCount = await CalculateAvailableTeachersAsync(
                    session,
                    totalTeachers,
                    allocatedTeachersInRequest);

                // ===== TÍNH TAs AVAILABLE THEO TEAM =====
                var totalAvailableTas = await CalculateTeamAvailabilitiesSimpleAsync(
                    session,
                    currentTopicIds,
                    allTeams,
                    allocatedTasByTeamInRequest);

                // Kiểm tra khả năng đáp ứng
                var canFulfillTeachers = availableTeacherCount >= teachersRequired;
                var canFulfillTas = totalAvailableTas >= tasRequired;
                var canFulfill = canFulfillTeachers && canFulfillTas;

                // Tạo warning message
                var warningParts = new List<string>();

                if (teachersRequired > 0)
                {
                    if (canFulfillTeachers)
                        warningParts.Add($"Có đủ {teachersRequired} giảng viên");
                    else
                        warningParts.Add($"THIẾU giảng viên: Yêu cầu {teachersRequired} nhưng chỉ có {availableTeacherCount} khả dụng");
                }

                if (tasRequired > 0)
                {
                    if (canFulfillTas)
                        warningParts.Add($"Có đủ {tasRequired} trợ giảng");
                    else
                        warningParts.Add($"THIẾU trợ giảng: Yêu cầu {tasRequired} nhưng tổng cộng chỉ có {totalAvailableTas} khả dụng từ tất cả nhóm");
                }

                var warningMessage = string.Join(". ", warningParts) + ".";

                sessionWarnings.Add(new SessionStaffWarningBM
                {
                    SessionId = session.SessionId,
                    SessionNo = session.SessionNo,
                    StartAt = session.StartAt,
                    EndAt = session.EndAt,
                    Location = session.Location ?? string.Empty,
                    TeachersRequired = teachersRequired,
                    TasRequired = tasRequired,
                    AvailableTeacherCount = availableTeacherCount,
                    AvailableTaCount = totalAvailableTas,
                    CanFulfillRequirement = canFulfill,
                    WarningMessage = warningMessage
                });

                // Track allocation trong request này (để tính cho sessions sau)
                if (canFulfillTeachers && teachersRequired > 0)
                {
                    // Giả định allocate teachers (không cần biết cụ thể ai)
                    for (int i = 0; i < teachersRequired; i++)
                    {
                        var dummyTeacherId = -(i + 1); // Dùng ID âm để đánh dấu
                        if (!allocatedTeachersInRequest.ContainsKey(dummyTeacherId))
                            allocatedTeachersInRequest[dummyTeacherId] = new List<(DateTime, DateTime)>();
                        
                        allocatedTeachersInRequest[dummyTeacherId].Add((session.StartAt, session.EndAt));
                    }
                }

                if (canFulfillTas && tasRequired > 0)
                {
                    // Giả định allocate team đầu tiên có topic phù hợp
                    var relevantTeam = allTeams
                        .FirstOrDefault(t => t.TeamTopics != null && 
                                           t.TeamTopics.Any(tt => currentTopicIds.Contains(tt.TopicId)));
                    
                    if (relevantTeam != null)
                    {
                        if (!allocatedTasByTeamInRequest.ContainsKey(relevantTeam.TeamId))
                            allocatedTasByTeamInRequest[relevantTeam.TeamId] = new List<(DateTime, DateTime, int)>();
                        
                        allocatedTasByTeamInRequest[relevantTeam.TeamId].Add((session.StartAt, session.EndAt, tasRequired));
                    }
                }
            }

            return new RequestApprovalWarningBM
            {
                RequestId = entity.RequestId,
                RequestCode = entity.RequestCode,
                RequestName = entity.RequestName,
                SessionWarnings = sessionWarnings
            };
        }

        /// <summary>
        /// Tính số teachers available (chỉ tính số lượng, không cần chi tiết members)
        /// </summary>
        private async Task<int> CalculateAvailableTeachersAsync(
            Session currentSession,
            int totalTeachers,
            Dictionary<long, List<(DateTime start, DateTime end)>> allocatedInRequest)
        {
            // Lấy sessions "sẽ diễn ra" trùng giờ
            var conflictingSessions = await UnitOfWork.SessionRepository
                .GetConflictingSessionsByStatusAsync(
                    currentSession.SessionId,
                    currentSession.StartAt,
                    currentSession.EndAt,
                    new[] { 
                        (short)SessionStatus.Approved,
                        (short)SessionStatus.Assigning,
                        (short)SessionStatus.AssignmentRejected,
                        (short)SessionStatus.Assigned,
                        (short)SessionStatus.Ongoing 
                    });

            // Trừ teachers đã bị chiếm bởi sessions khác
            var reservedByOtherSessions = conflictingSessions.Sum(s => s.TeachersRequired ?? 0);

            // Trừ teachers đã allocate trong request này
            var reservedInRequest = allocatedInRequest.Values
                .SelectMany(allocations => allocations)
                .Count(a => currentSession.StartAt < a.end && currentSession.EndAt > a.start);

            var available = totalTeachers - reservedByOtherSessions - reservedInRequest;
            return Math.Max(0, available);
        }

        /// <summary>
        /// Tính TAs available (chỉ tính tổng số lượng, không cần chi tiết teams)
        /// </summary>
        private async Task<int> CalculateTeamAvailabilitiesSimpleAsync(
            Session currentSession,
            HashSet<long> currentTopicIds,
            List<Team> allTeams,
            Dictionary<long, List<(DateTime start, DateTime end, int count)>> allocatedInRequest)
        {
            // Lọc teams có topic phù hợp
            var relevantTeams = allTeams
                .Where(t => t.TeamTopics != null && 
                           t.TeamTopics.Any(tt => currentTopicIds.Contains(tt.TopicId)))
                .ToList();

            if (relevantTeams.Count == 0)
                return 0;

            // Lấy sessions "sẽ diễn ra" trùng giờ
            var conflictingSessions = await UnitOfWork.SessionRepository
                .GetConflictingSessionsByStatusAsync(
                    currentSession.SessionId,
                    currentSession.StartAt,
                    currentSession.EndAt,
                    new[] { 
                        (short)SessionStatus.Approved,
                        (short)SessionStatus.Assigning,
                        (short)SessionStatus.AssignmentRejected,
                        (short)SessionStatus.Assigned,
                        (short)SessionStatus.Ongoing 
                    });

            // Tính TAs đã bị reserve (không phân biệt team)
            var totalReserved = 0;

            foreach (var conflictSession in conflictingSessions)
            {
                var conflictTopicIds = await GetSessionTopicIdsAsync(conflictSession);
                
                var tasRequired = conflictSession.TasRequired ?? 0;
                if (tasRequired == 0)
                    continue;

                // Tìm teams có thể phụ trách session conflict (có topic phù hợp)
                var potentialTeamIds = allTeams
                    .Where(t => t.TeamTopics != null && 
                               t.TeamTopics.Any(tt => conflictTopicIds.Contains(tt.TopicId)))
                    .Select(t => t.TeamId)
                    .ToHashSet();

                // Nếu có ít nhất 1 team trong relevantTeams có thể phụ trách → trừ TAs
                if (relevantTeams.Any(team => potentialTeamIds.Contains(team.TeamId)))
                {
                    totalReserved += tasRequired;
                }
            }

            // Tính tổng TAs available từ tất cả teams
            var taRoleId = (long)StaffRole.Ta;
            var totalAvailable = 0;

            foreach (var team in relevantTeams)
            {
                // Đếm TAs trong team (tính cả leader nếu tham gia với TA)
                var totalTaCount = team.Members?
                    .Count(m => m.RoleId == taRoleId ) ?? 0;

                totalAvailable += totalTaCount;
            }

            // Trừ TAs đã bị reserve
            totalAvailable = Math.Max(0, totalAvailable - totalReserved);

            // Trừ TAs đã bị allocate trong request này
            var totalAllocated = allocatedInRequest.Values
                .SelectMany(allocations => allocations)
                .Where(a => currentSession.StartAt < a.end && currentSession.EndAt > a.start)
                .Sum(a => a.count);

            totalAvailable = Math.Max(0, totalAvailable - totalAllocated);

            return totalAvailable;
        }



        /// <summary>
        /// Lấy topic IDs của session
        /// </summary>
        private async Task<HashSet<long>> GetSessionTopicIdsAsync(Session session)
        {
            var topicIds = new HashSet<long>();

            // EventSession: lấy từ EventSessionTopics
            if (session.EventSession != null)
            {
                var eventTopicIds = session.EventSession.EventSessionTopics?
                    .Select(est => est.TopicId)
                    .ToList() ?? new List<long>();
                
                foreach (var id in eventTopicIds)
                    topicIds.Add(id);
            }

            // SubjectSession: lấy từ Subject.TopicId
            if (session.SubjectSession?.Subject?.TopicId != null)
            {
                topicIds.Add(session.SubjectSession.Subject.TopicId.Value);
            }

            return topicIds;
        }





        public async Task<RequestBM?> PrepareTeamAssignmentsAsync(long id)
        {
            if (id <= 0)
                throw new ArgumentException("Mã yêu cầu không hợp lệ");

            var entity = await UnitOfWork.RequestRepository.GetForApprovalAsync(id);
            if (entity == null)
                throw new NotFoundException("Không tìm thấy yêu cầu này");
            if (entity.Status != (short)RequestStatus.Approved)
                throw new ArgumentException("Chỉ có thể chuẩn bị phân công cho yêu cầu đã được duyệt.");

            // Tất cả session phải được gán đội trước
            var sessionWithoutTeam = entity.Sessions?
                .FirstOrDefault(s => s.TeamSessions == null || !s.TeamSessions.Any());
            if (sessionWithoutTeam != null)
                throw new ArgumentException("Phải gán đội cho tất cả các buổi trước khi chuẩn bị phân công.");

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                foreach (var session in entity.Sessions ?? Enumerable.Empty<Session>())
                {
                    foreach (var teamSession in session.TeamSessions ?? Enumerable.Empty<TeamSession>())
                    {
                        var leaderId = teamSession.Team?.LeaderMemberId;
                        var tasRequired = teamSession.TasRequired ?? 0;

                        if (tasRequired <= 0)
                            continue; // Session không cần TA → bỏ qua, không tạo assignment

                        // Tạo TA assignment rỗng theo số slot của team, chưa có thì mới tạo
                        var existingTaCount = session.Assignments?
                            .Count(a => a.StaffRole == StaffRole.Ta.ToString()
                                     && a.AssignedByMemberId == leaderId) ?? 0;

                        for (var i = existingTaCount; i < tasRequired; i++)
                        {
                            await UnitOfWork.AssignmentRepository.AddAsync(new Assignment
                            {
                                SessionId = session.SessionId,
                                StaffRole = StaffRole.Ta.ToString(),
                                Status = (short)AssignmentStatus.Pending,
                                AssignedByMemberId = leaderId
                            });
                        }
                    }
                }

                await UnitOfWork.SaveChangesAsync();

                // Thông báo cho từng Team Leader
                var leaderIds = entity.Sessions?
                    .SelectMany(s => s.TeamSessions ?? Enumerable.Empty<TeamSession>())
                    .Select(ts => ts.Team?.LeaderMemberId)
                    .Where(lid => lid.HasValue)
                    .Select(lid => lid!.Value)
                    .Distinct()
                    .ToList() ?? new List<long>();

                string sessionTypePlural = entity.SubjectId.HasValue
                    ? "buổi học"
                    : entity.EventId.HasValue ? "buổi sự kiện" : "buổi";

                if (leaderIds.Any())
                {
                    await _notificationService.SendPushToMembersAsync(
                        memberIds: leaderIds,
                        type: "REQUEST",
                        title: "Có phân công mới",
                        message: $"Bạn được giao quản lý các {sessionTypePlural} của yêu cầu {entity.RequestCode}. Vui lòng tiến hành phân công nhân sự."
                    );
                }

                await transaction.CommitAsync();
                return _mapper.Map<RequestBM>(entity);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<RequestBM?> RejectAsync(long id, string? reason = null, long? approvedByMemberId = null)
        {
            if (id <= 0)
                throw new ArgumentException("Mã yêu cầu không hợp lệ");

            var entity = await UnitOfWork.RequestRepository.GetForRejectAsync(id);

            if (entity == null)
                throw new NotFoundException("Không tìm thấy yêu cầu này");

            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Lý do từ chối là bắt buộc và không được để trống");
            if (reason.Length > 255)
                throw new ArgumentException("Lý do từ chối vượt quá ký tự cho phép (255 ký tự)");



            if (entity.Status != (short)RequestStatus.Pending)
                throw new ArgumentException(
                    "Chỉ có thể từ chối yêu cầu đang ở trạng thái Chờ duyệt."); 
    

            entity.Status = (short)RequestStatus.Rejected;

            // Cập nhật tất cả sessions sang Rejected
            // Note: Không cần xử lý reservation vì request đang Pending chưa có reservation
            foreach (var session in entity.Sessions ?? Enumerable.Empty<Session>())
            {
                session.Status = (short)SessionStatus.Rejected;
            }

            // Tìm số lần từ chối cao nhất trong reason hiện có (vd: "Từ chối lần 3" -> 3)
            var existingReason = entity.Reason ?? string.Empty;
            var matches = Regex.Matches(existingReason, @"Từ chối lần (\d+)");
            var maxN = 0;
            foreach (Match m in matches)
            {
                if (m.Success && int.TryParse(m.Groups[1].Value, out var n) && n > maxN)
                    maxN = n;
            }
            var nextN = maxN + 1;

            var newEntry = string.IsNullOrWhiteSpace(reason)
                ? $"Từ chối lần {nextN}"
                : $"Từ chối lần {nextN}: {reason.Trim()}";

            entity.Reason = string.IsNullOrWhiteSpace(existingReason)
                ? newEntry
                : existingReason + "\n" + newEntry;

            entity.ApprovedAt = null;

            if (approvedByMemberId.HasValue)
            {
                var member = await UnitOfWork.MemberRepository
                    .GetByIdAsync(approvedByMemberId.Value);
                if (member == null)
                    throw new ArgumentException($"Member với Id {approvedByMemberId} không tồn tại.");
            }
            entity.ApprovedByMemberId = approvedByMemberId; // Người duyệt/từ chối
            entity.UpdatedAt = VietnamTimeHelper.Now();

            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                UnitOfWork.RequestRepository.Update(entity);
                await UnitOfWork.SaveChangesAsync();

                if (approvedByMemberId.HasValue)
                {
                    var manager = await UnitOfWork.MemberRepository.GetByIdAsync(approvedByMemberId.Value);

                    await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                        manager.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                        (short)AuditEntityType.Request,
                        "REJECT_REQUEST",
                        $"Manager {manager.FullName} đã từ chối request {entity.RequestCode} (RequestId: {entity.RequestId}) " +
                        $"lần {nextN}. Lý do: {reason.Trim()}",
                        entity.RequestId
                    );
                }
                await UnitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();

                // ===== NOTIFICATION =====
                // Gửi SAU KHI commit transaction để không bị rollback nếu notification fail
                // Gửi cho Program Coordinator (người tạo request)
                if (entity.ProgramCoordinatorId.HasValue)
                {
                    try
                    {
                        await _notificationService.SendPushToMembersAsync(
                            memberIds: new List<long> { entity.ProgramCoordinatorId.Value },
                            type: "REQUEST",
                            title: "Yêu cầu bị từ chối",
                            message: $"Yêu cầu {entity.RequestCode} đã bị từ chối lần {nextN}. Lý do: {reason.Trim()}"
                        );
                    }
                    catch (Exception ex)
                    {
                        // Log lỗi nhưng không throw để không ảnh hưởng response
                        _logger.LogError(ex, "Failed to send rejection notification for RequestId: {RequestId}", entity.RequestId);
                    }
                }

                return _mapper.Map<RequestBM>(entity);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<PagedResult<RequestBM>> GetPagedByTeamAsync(
            long teamId,
            int pageNumber,
            int pageSize)
        {
            if (teamId <= 0)
                throw new ArgumentException("TeamId phải lớn hơn 0.");

            var team = await UnitOfWork.TeamRepository.GetByIdAsync(teamId);
            if (team == null)
                throw new ArgumentException($"Team với Id {teamId} không tồn tại.");

            if (pageNumber <= 0)
                pageNumber = 1;
            if (pageSize <= 0)
                pageSize = 10;

            var (entities, total) = await UnitOfWork.RequestRepository
                .GetPagedByTeamAsync(teamId, pageNumber, pageSize);

            var items = _mapper.Map<IReadOnlyList<RequestBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<RequestBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }


        public async Task<bool> DeleteAsync(long id, long memberId)
        {
            if (id <= 0)
                throw new ArgumentException("Mã yêu cầu không hợp lệ.");

            if (memberId <= 0)
                throw new ArgumentException("Mã thành viên không hợp lệ.");

            // Lấy request với sessions để kiểm tra
            var entity = await UnitOfWork.RequestRepository.GetByIdWithSessionsAsync(id);
            
            if (entity == null)
                return false;

            // Kiểm tra người xóa có phải là người tạo không
            if (entity.ProgramCoordinatorId != memberId)
                throw new UnauthorizedAccessException("Bạn không có quyền xóa yêu cầu của người khác.");

            // Kiểm tra trạng thái - chỉ cho phép xóa khi Pending
            if (entity.Status != (short)RequestStatus.Pending)
                throw new ArgumentException("Chỉ có thể xóa yêu cầu đang ở trạng thái Chờ duyệt.");

            // Lấy thông tin member để ghi audit log
            var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
            if (member == null)
                throw new NotFoundException($"Không tìm thấy thành viên với Id {memberId}.");

            var actorName = member.FullName ?? "Unknown";

            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                // Xóa các sessions và các entity liên quan
                foreach (var session in entity.Sessions?.ToList() ?? new List<Session>())
                {
                    // Xóa TeamSessions
                    if (session.TeamSessions != null)
                    {
                        foreach (var ts in session.TeamSessions.ToList())
                        {
                            UnitOfWork.TeamSessionRepository.Delete(ts);
                        }
                    }

                    // Xóa Assignments
                    if (session.Assignments != null)
                    {
                        foreach (var assignment in session.Assignments.ToList())
                        {
                            UnitOfWork.AssignmentRepository.Delete(assignment);
                        }
                    }

                    // Xóa Attendances
                    if (session.Attendances != null)
                    {
                        foreach (var attendance in session.Attendances.ToList())
                        {
                            UnitOfWork.AttendanceRepository.Delete(attendance);
                        }
                    }

                    // Xóa Contracts
                    if (session.Contracts != null)
                    {
                        foreach (var contract in session.Contracts.ToList())
                        {
                            UnitOfWork.ContractRepository.Delete(contract);
                        }
                    }

                    // Xóa TaskReports
                    if (session.TaskReports != null)
                    {
                        foreach (var taskReport in session.TaskReports.ToList())
                        {
                            UnitOfWork.TaskReportRepository.Delete(taskReport);
                        }
                    }

                    // Xóa Session
                    UnitOfWork.SessionRepository.Delete(session);
                }

                // Xóa Attachments của Request
                if (entity.Attachments != null)
                {
                    foreach (var attachment in entity.Attachments.ToList())
                    {
                        UnitOfWork.AttachmentRepository.Delete(attachment);
                    }
                }

                // Xóa Request
                UnitOfWork.RequestRepository.Delete(entity);
                await UnitOfWork.SaveChangesAsync();

                // Ghi Audit Log
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    member.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Request,
                    "DELETE_REQUEST",
                    $"{actorName} đã xóa request \"{entity.RequestCode}\" (Id: {entity.RequestId}, Sessions: {entity.SessionsRequired})",
                    entity.RequestId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

    }
}
