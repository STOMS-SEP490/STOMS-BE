using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class RequestService : CrudService<Request, RequestBM>, IRequestService
    {
        private readonly IMapper _mapper;

        public RequestService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Request> GetRepository()
            => UnitOfWork.RequestRepository;

        /// <summary>
        /// Sinh RequestCode dạng YC-{S|C|E}-{refCode}-{6 số ngẫu nhiên}.
        /// Dùng random + kiểm tra trùng (AnyAsync), tránh COUNT(*) để tăng tốc.
        /// </summary>
        private async Task<string> GenerateRequestCodeAsync(RequestBM model)
        {
            string typePrefix;
            string refCode;

            if (model.SubjectId.HasValue)
            {
                typePrefix = "S";
                var subject = await UnitOfWork.DbContext.Subjects
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.SubjectId == model.SubjectId);
                refCode = subject?.SubjectCode ?? model.SubjectId.ToString();
            }
            else if (model.CourseId.HasValue)
            {
                typePrefix = "C";
                var course = await UnitOfWork.DbContext.Courses
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.CourseId == model.CourseId);
                refCode = course?.CourseCode ?? model.CourseId.ToString();
            }
            else
            {
                typePrefix = "E";
                refCode = "TBD";
            }

            var prefix = $"YC-{typePrefix}-{refCode}-";
            const int maxRetries = 5;

            for (var i = 0; i < maxRetries; i++)
            {
                var seq = Random.Shared.Next(100000, 1000000).ToString(); // 6 chữ số, thread-safe
                var code = prefix + seq;

                var exists = await UnitOfWork.DbContext.Requests
                    .AsNoTracking()
                    .AnyAsync(r => r.RequestCode == code);

                if (!exists)
                    return code;
            }

            // Fallback hiếm khi xảy ra: dùng count như cũ
            var count = await UnitOfWork.DbContext.Requests
                .AsNoTracking()
                .CountAsync(r => r.RequestCode != null && r.RequestCode.StartsWith(prefix));
            return prefix + (count + 1).ToString("D6");
        }

        public override async Task<RequestBM> CreateAsync(RequestBM model)
        {
            var typeCount = (model.SubjectId.HasValue ? 1 : 0)
                + (model.CourseId.HasValue ? 1 : 0)
                + (model.EventId.HasValue ? 1 : 0);

            if (typeCount == 0)
                throw new ArgumentException("Phải chọn đúng một trong: Môn học, Khóa học hoặc Sự kiện.");
            if (typeCount > 1)
                throw new ArgumentException("Chỉ được chọn một trong: Môn học, Khóa học hoặc Sự kiện, không chọn nhiều loại cùng lúc.");

            if (!model.ProgramCoordinatorId.HasValue || model.ProgramCoordinatorId <= 0)
                throw new ArgumentException("ProgramCoordinatorId (người tạo yêu cầu) là bắt buộc và phải hợp lệ.");
            var programCoordinatorExists = await UnitOfWork.DbContext.Members
                .AsNoTracking()
                .AnyAsync(m => m.MemberId == model.ProgramCoordinatorId.Value);
            if (!programCoordinatorExists)
                throw new ArgumentException($"Member (Program Coordinator) với Id {model.ProgramCoordinatorId} không tồn tại.");

            if (model.SubjectId.HasValue)
            {
                var subjectExists = await UnitOfWork.DbContext.Subjects
                    .AsNoTracking()
                    .AnyAsync(s => s.SubjectId == model.SubjectId);
                if (!subjectExists)
                    throw new ArgumentException($"Môn học với Id {model.SubjectId} không tồn tại.");
            }
            if (model.CourseId.HasValue)
            {
                var courseExists = await UnitOfWork.DbContext.Courses
                    .AsNoTracking()
                    .AnyAsync(c => c.CourseId == model.CourseId);
                if (!courseExists)
                    throw new ArgumentException($"Khóa học với Id {model.CourseId} không tồn tại.");
            }
            if (model.EventId.HasValue)
            {
                var eventExists = await UnitOfWork.DbContext.Events
                    .AsNoTracking()
                    .AnyAsync(e => e.EventId == model.EventId);
                if (!eventExists)
                    throw new ArgumentException($"Sự kiện với Id {model.EventId} không tồn tại.");
            }

            if (model.Sessions == null || !model.Sessions.Any())
                throw new ArgumentException("Phải có ít nhất một phiên.");

            // Validate số lượng phiên và duration theo Subject, Course hoặc Event
            if (model.SubjectId.HasValue)
            {
                var subject = await UnitOfWork.DbContext.Subjects
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.SubjectId == model.SubjectId.Value);
                if (subject == null)
                    throw new ArgumentException($"Môn học với Id {model.SubjectId} không tồn tại.");

                if (model.Sessions.Count != subject.NumberOfSession)
                    throw new ArgumentException(
                        $"Số lượng phiên phải bằng {subject.NumberOfSession} theo môn học đã chọn (hiện gửi {model.Sessions.Count} phiên).");

                var subjectSessions = await UnitOfWork.DbContext.SubjectSessions
                    .AsNoTracking()
                    .Where(ss => ss.SubjectId == model.SubjectId.Value)
                    .OrderBy(ss => ss.SessionNo)
                    .ToListAsync();

                foreach (var s in model.Sessions)
                {
                    var expectedDuration = subjectSessions
                        .FirstOrDefault(ss => ss.SessionNo == s.SessionNo)?.Duration
                        ?? subject.Duration;
                    var actualDuration = s.EndAt - s.StartAt;
                    var diffMinutes = Math.Abs((actualDuration - expectedDuration).TotalMinutes);
                    if (diffMinutes > 1)
                        throw new ArgumentException(
                            $"Phiên {s.SessionNo}: Thời lượng phiên (từ {s.StartAt:HH:mm} đến {s.EndAt:HH:mm}) không đúng với môn học. Thời lượng theo cấu hình: {expectedDuration.TotalMinutes:F0} phút.");
                }
            }
            else if (model.CourseId.HasValue)
            {
                var course = await UnitOfWork.DbContext.Courses
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.CourseId == model.CourseId.Value);
                if (course == null)
                    throw new ArgumentException($"Khóa học với Id {model.CourseId} không tồn tại.");

                if (model.Sessions.Count != course.NumberOfSession)
                    throw new ArgumentException(
                        $"Số lượng phiên phải bằng {course.NumberOfSession} theo khóa học đã chọn (hiện gửi {model.Sessions.Count} phiên).");

                foreach (var s in model.Sessions)
                {
                    var expectedDuration = course.Duration;
                    var actualDuration = s.EndAt - s.StartAt;
                    var diffMinutes = Math.Abs((actualDuration - expectedDuration).TotalMinutes);
                    if (diffMinutes > 1)
                        throw new ArgumentException(
                            $"Phiên {s.SessionNo}: Thời lượng phiên (từ {s.StartAt:HH:mm} đến {s.EndAt:HH:mm}) không đúng với khóa học. Thời lượng theo cấu hình: {expectedDuration.TotalMinutes:F0} phút.");
                }
            }
            else if (model.EventId.HasValue)
            {
                var ev = await UnitOfWork.DbContext.Events
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.EventId == model.EventId.Value);
                if (ev == null)
                    throw new ArgumentException($"Sự kiện với Id {model.EventId} không tồn tại.");

                if (model.Sessions.Count != ev.NumberOfSession)
                    throw new ArgumentException(
                        $"Số lượng phiên phải bằng {ev.NumberOfSession} theo sự kiện đã chọn (hiện gửi {model.Sessions.Count} phiên).");

                var eventSessions = await UnitOfWork.DbContext.EventSessions
                    .AsNoTracking()
                    .Where(es => es.EventId == model.EventId.Value)
                    .OrderBy(es => es.SessionNo)
                    .ToListAsync();

                foreach (var s in model.Sessions)
                {
                    var expectedDuration = eventSessions
                        .FirstOrDefault(es => es.SessionNo == s.SessionNo)?.Duration
                        ?? ev.Duration;
                    var actualDuration = s.EndAt - s.StartAt;
                    var diffMinutes = Math.Abs((actualDuration - expectedDuration).TotalMinutes);
                    if (diffMinutes > 1)
                        throw new ArgumentException(
                            $"Phiên {s.SessionNo}: Thời lượng phiên (từ {s.StartAt:HH:mm} đến {s.EndAt:HH:mm}) không đúng với sự kiện. Thời lượng theo cấu hình: {expectedDuration.TotalMinutes:F0} phút.");
                }
            }

            var attachmentItems = model.Attachments?.ToList() ?? new List<AttachmentBM>();
            foreach (var att in attachmentItems)
            {
                if (string.IsNullOrWhiteSpace(att.FileName))
                    throw new ArgumentException("FileName của attachment không được để trống.");
                if (string.IsNullOrWhiteSpace(att.FileUrl))
                    throw new ArgumentException("FileUrl của attachment không được để trống.");

                // Ưu tiên UploadedByMemberId, fallback sang ProgramCoordinatorId
                var uploaderMemberId = att.UploadedByMemberId > 0
                    ? att.UploadedByMemberId
                    : model.ProgramCoordinatorId;

                if (!uploaderMemberId.HasValue || uploaderMemberId <= 0)
                    throw new ArgumentException("UploadedByMemberId hoặc ProgramCoordinatorId phải có giá trị cho attachment.");

                var memberExists = await UnitOfWork.DbContext.Members
                    .AsNoTracking()
                    .AnyAsync(m => m.MemberId == uploaderMemberId.Value);
                if (!memberExists)
                    throw new ArgumentException($"Member với Id {uploaderMemberId} không tồn tại.");
            }

            var entity = _mapper.Map<Request>(model);
            entity.Status = (short)RequestStatus.Pending;
            entity.RequestCode = await GenerateRequestCodeAsync(model);
            entity.SessionsRequired = model.Sessions.Count;
            entity.Sessions = new List<Session>();

            foreach (var s in model.Sessions)
            {
                if (s.EndAt <= s.StartAt)
                    throw new ArgumentException($"Phiên {s.SessionNo}: Giờ kết thúc phải sau giờ bắt đầu.");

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
                    BorrowingId = s.BorrowingId,
                    ReservationId = s.ReservationId
                });
            }

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                await UnitOfWork.RequestRepository.AddAsync(entity);
                await UnitOfWork.SaveChangesAsync();

                foreach (var att in attachmentItems)
                {
                    var uploaderMemberId = att.UploadedByMemberId > 0
                        ? att.UploadedByMemberId
                        : model.ProgramCoordinatorId!.Value;

                    var attachment = new Attachment
                    {
                        RequestId = entity.RequestId,
                        UploadedByMemberId = uploaderMemberId,
                        FileName = att.FileName,
                        FileUrl = att.FileUrl,
                        UploadedAt = VietnamTimeHelper.Now()
                    };
                    await UnitOfWork.AttachmentRepository.AddAsync(attachment);
                }
                await UnitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                return await GetByIdAsync(entity.RequestId, includeDetails: true);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<RequestBM?> CancelAsync(long id, string? reason = null)
        {
            var repo = UnitOfWork.RequestRepository;
            var entity = await repo.GetByIdAsync(id, trackChanges: true);

            if (entity == null)
                return null;

            entity.Status = (short)RequestStatus.Cancelled;
            if (!string.IsNullOrWhiteSpace(reason))
                entity.Reason = reason;
            entity.UpdatedAt = VietnamTimeHelper.Now();

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                repo.Update(entity);
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return _mapper.Map<RequestBM>(entity);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public override async Task<RequestBM> UpdateAsync(long id, RequestBM model)
        {
            var db = UnitOfWork.DbContext;
            var entity = await db.Requests
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.TeamSessions)
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.Assignments)
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.Attendances)
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.Contracts)
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.TaskReports)
                .Include(r => r.Attachments)
                .FirstOrDefaultAsync(r => r.RequestId == id);

            if (entity == null)
                return null;

            var allowedStatuses = new[] { (short)RequestStatus.Pending, (short)RequestStatus.Rejected };
            if (!allowedStatuses.Contains(entity.Status))
                throw new ArgumentException(
                    "Chỉ có thể chỉnh sửa yêu cầu đang ở trạng thái Pending hoặc Rejected.");

            // Validate giống Create
            var typeCount = (model.SubjectId.HasValue ? 1 : 0)
                + (model.CourseId.HasValue ? 1 : 0)
                + (model.EventId.HasValue ? 1 : 0);

            if (typeCount == 0)
                throw new ArgumentException("Phải chọn đúng một trong: Môn học, Khóa học hoặc Sự kiện.");
            if (typeCount > 1)
                throw new ArgumentException("Chỉ được chọn một trong: Môn học, Khóa học hoặc Sự kiện, không chọn nhiều loại cùng lúc.");

            if (!model.ProgramCoordinatorId.HasValue || model.ProgramCoordinatorId <= 0)
                throw new ArgumentException("ProgramCoordinatorId (người tạo yêu cầu) là bắt buộc và phải hợp lệ.");
            var programCoordinatorExists = await db.Members
                .AsNoTracking()
                .AnyAsync(m => m.MemberId == model.ProgramCoordinatorId.Value);
            if (!programCoordinatorExists)
                throw new ArgumentException($"Member (Program Coordinator) với Id {model.ProgramCoordinatorId} không tồn tại.");

            if (model.SubjectId.HasValue)
            {
                var subjectExists = await db.Subjects.AsNoTracking().AnyAsync(s => s.SubjectId == model.SubjectId);
                if (!subjectExists)
                    throw new ArgumentException($"Môn học với Id {model.SubjectId} không tồn tại.");
            }
            if (model.CourseId.HasValue)
            {
                var courseExists = await db.Courses.AsNoTracking().AnyAsync(c => c.CourseId == model.CourseId);
                if (!courseExists)
                    throw new ArgumentException($"Khóa học với Id {model.CourseId} không tồn tại.");
            }
            if (model.EventId.HasValue)
            {
                var eventExists = await db.Events.AsNoTracking().AnyAsync(e => e.EventId == model.EventId);
                if (!eventExists)
                    throw new ArgumentException($"Sự kiện với Id {model.EventId} không tồn tại.");
            }

            if (model.Sessions == null || !model.Sessions.Any())
                throw new ArgumentException("Phải có ít nhất một phiên.");

            if (model.SubjectId.HasValue)
            {
                var subject = await db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.SubjectId == model.SubjectId.Value);
                if (subject == null)
                    throw new ArgumentException($"Môn học với Id {model.SubjectId} không tồn tại.");
                if (model.Sessions.Count != subject.NumberOfSession)
                    throw new ArgumentException(
                        $"Số lượng phiên phải bằng {subject.NumberOfSession} theo môn học đã chọn (hiện gửi {model.Sessions.Count} phiên).");
                var subjectSessions = await db.SubjectSessions.AsNoTracking()
                    .Where(ss => ss.SubjectId == model.SubjectId.Value).OrderBy(ss => ss.SessionNo).ToListAsync();
                foreach (var s in model.Sessions)
                {
                    var expectedDuration = subjectSessions.FirstOrDefault(ss => ss.SessionNo == s.SessionNo)?.Duration ?? subject.Duration;
                    var actualDuration = s.EndAt - s.StartAt;
                    if (Math.Abs((actualDuration - expectedDuration).TotalMinutes) > 1)
                        throw new ArgumentException(
                            $"Phiên {s.SessionNo}: Thời lượng phiên không đúng với môn học. Thời lượng theo cấu hình: {expectedDuration.TotalMinutes:F0} phút.");
                }
            }
            else if (model.CourseId.HasValue)
            {
                var course = await db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.CourseId == model.CourseId.Value);
                if (course == null)
                    throw new ArgumentException($"Khóa học với Id {model.CourseId} không tồn tại.");
                if (model.Sessions.Count != course.NumberOfSession)
                    throw new ArgumentException(
                        $"Số lượng phiên phải bằng {course.NumberOfSession} theo khóa học đã chọn (hiện gửi {model.Sessions.Count} phiên).");
                foreach (var s in model.Sessions)
                {
                    var actualDuration = s.EndAt - s.StartAt;
                    if (Math.Abs((actualDuration - course.Duration).TotalMinutes) > 1)
                        throw new ArgumentException(
                            $"Phiên {s.SessionNo}: Thời lượng phiên không đúng với khóa học. Thời lượng theo cấu hình: {course.Duration.TotalMinutes:F0} phút.");
                }
            }
            else if (model.EventId.HasValue)
            {
                var ev = await db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.EventId == model.EventId.Value);
                if (ev == null)
                    throw new ArgumentException($"Sự kiện với Id {model.EventId} không tồn tại.");
                if (model.Sessions.Count != ev.NumberOfSession)
                    throw new ArgumentException(
                        $"Số lượng phiên phải bằng {ev.NumberOfSession} theo sự kiện đã chọn (hiện gửi {model.Sessions.Count} phiên).");
                var eventSessions = await db.EventSessions.AsNoTracking()
                    .Where(es => es.EventId == model.EventId.Value).OrderBy(es => es.SessionNo).ToListAsync();
                foreach (var s in model.Sessions)
                {
                    var expectedDuration = eventSessions.FirstOrDefault(es => es.SessionNo == s.SessionNo)?.Duration ?? ev.Duration;
                    var actualDuration = s.EndAt - s.StartAt;
                    if (Math.Abs((actualDuration - expectedDuration).TotalMinutes) > 1)
                        throw new ArgumentException(
                            $"Phiên {s.SessionNo}: Thời lượng phiên không đúng với sự kiện. Thời lượng theo cấu hình: {expectedDuration.TotalMinutes:F0} phút.");
                }
            }

            var attachmentItems = model.Attachments?.ToList() ?? new List<AttachmentBM>();
            foreach (var att in attachmentItems)
            {
                if (string.IsNullOrWhiteSpace(att.FileName))
                    throw new ArgumentException("FileName của attachment không được để trống.");
                if (string.IsNullOrWhiteSpace(att.FileUrl))
                    throw new ArgumentException("FileUrl của attachment không được để trống.");
                var uploaderMemberId = att.UploadedByMemberId > 0 ? att.UploadedByMemberId : model.ProgramCoordinatorId;
                if (!uploaderMemberId.HasValue || uploaderMemberId <= 0)
                    throw new ArgumentException("UploadedByMemberId hoặc ProgramCoordinatorId phải có giá trị cho attachment.");
                var memberExists = await db.Members.AsNoTracking().AnyAsync(m => m.MemberId == uploaderMemberId.Value);
                if (!memberExists)
                    throw new ArgumentException($"Member với Id {uploaderMemberId} không tồn tại.");
            }

            // Cập nhật các trường Request (không đổi RequestCode)
            entity.ProgramCoordinatorId = model.ProgramCoordinatorId;
            entity.SubjectId = model.SubjectId;
            entity.CourseId = model.CourseId;
            entity.EventId = model.EventId;
            entity.StartDate = model.StartDate;
            entity.RequestName = model.RequestName ?? string.Empty;
            entity.CustomerName = model.CustomerName ?? string.Empty;
            entity.Note = model.Note;
            entity.SessionsRequired = model.Sessions.Count;
            entity.Status = (short)RequestStatus.Pending;
            entity.ApprovedAt = null;
            entity.ApprovedByMemberId = null;
            entity.UpdatedAt = VietnamTimeHelper.Now();

            // Validate EndAt > StartAt cho từng session
            foreach (var s in model.Sessions)
            {
                if (s.EndAt <= s.StartAt)
                    throw new ArgumentException($"Phiên {s.SessionNo}: Giờ kết thúc phải sau giờ bắt đầu.");
            }

            await using var transaction = await db.Database.BeginTransactionAsync();

            try
            {
                foreach (var session in entity.Sessions)
                {
                    if (session.TeamSessions != null && session.TeamSessions.Any())
                        db.TeamSessions.RemoveRange(session.TeamSessions);
                    if (session.Assignments != null && session.Assignments.Any())
                        db.Assignments.RemoveRange(session.Assignments);
                    if (session.Attendances != null && session.Attendances.Any())
                        db.Attendances.RemoveRange(session.Attendances);
                    if (session.Contracts != null && session.Contracts.Any())
                        db.Contracts.RemoveRange(session.Contracts);
                    if (session.TaskReports != null && session.TaskReports.Any())
                        db.TaskReports.RemoveRange(session.TaskReports);
                }
                db.Sessions.RemoveRange(entity.Sessions);
                db.Attachments.RemoveRange(entity.Attachments);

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

                foreach (var att in attachmentItems)
                {
                    var uploaderMemberId = att.UploadedByMemberId > 0
                        ? att.UploadedByMemberId
                        : model.ProgramCoordinatorId!.Value;
                    db.Attachments.Add(new Attachment
                    {
                        RequestId = entity.RequestId,
                        UploadedByMemberId = uploaderMemberId,
                        FileName = att.FileName,
                        FileUrl = att.FileUrl,
                        UploadedAt = VietnamTimeHelper.Now()
                    });
                }

                UnitOfWork.RequestRepository.Update(entity);
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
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
            var db = UnitOfWork.DbContext;
            var entity = await db.Requests
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.TeamSessions)
                        .ThenInclude(ts => ts.Team)
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.Assignments)
                .FirstOrDefaultAsync(r => r.RequestId == id);

            if (entity == null)
                return null;

            var sessionWithoutTeam = entity.Sessions?
                .FirstOrDefault(s => s.TeamSessions == null || !s.TeamSessions.Any());

            if (sessionWithoutTeam != null)
                throw new ArgumentException(
                    "Phải gán đội cho tất cả các phiên trước khi duyệt.");

            await using var transaction =
                await db.Database.BeginTransactionAsync();

            try
            {
                // Tạo các Assignment trống theo cấu hình TeamSession của từng session
                foreach (var session in entity.Sessions ?? Enumerable.Empty<Session>())
                {
                    // Nếu session đã có assignment (do tạo trước đó) thì bỏ qua để tránh nhân đôi
                    if (session.Assignments != null && session.Assignments.Any())
                        continue;

                    foreach (var teamSession in session.TeamSessions ?? Enumerable.Empty<TeamSession>())
                    {
                        var leaderId = teamSession.Team?.LeaderMemberId;
                        var teachersRequired = teamSession.TeachersRequired ?? 0;
                        var tasRequired = teamSession.TasRequired ?? 0;

                        for (var i = 0; i < teachersRequired; i++)
                        {
                            await UnitOfWork.AssignmentRepository.AddAsync(new Assignment
                            {
                                SessionId = session.SessionId,
                                StaffRole = StaffRole.Teacher.ToString(),
                                Status = (short)AssignmentStatus.Pending,
                                AssignedByMemberId = leaderId
                            });
                        }

                        for (var i = 0; i < tasRequired; i++)
                        {
                            await UnitOfWork.AssignmentRepository.AddAsync(new Assignment
                            {
                                SessionId = session.SessionId,
                                StaffRole = StaffRole.TeachingAssistant.ToString(),
                                Status = (short)AssignmentStatus.Pending,
                                AssignedByMemberId = leaderId
                            });
                        }
                    }
                }

            entity.Status = (short)RequestStatus.Approved;
            entity.ApprovedAt = VietnamTimeHelper.Now();

            foreach (var session in entity.Sessions ?? Enumerable.Empty<Session>())
            {
                session.Status = (short)SessionStatus.Approved;
            }

            if (approvedByMemberId.HasValue)
            {
                var memberExists = await db.Members
                    .AsNoTracking()
                    .AnyAsync(m => m.MemberId == approvedByMemberId.Value);
                if (!memberExists)
                    throw new ArgumentException($"Member với Id {approvedByMemberId} không tồn tại.");
            }
            entity.ApprovedByMemberId = approvedByMemberId;
            entity.UpdatedAt = VietnamTimeHelper.Now();

                UnitOfWork.RequestRepository.Update(entity);
                await UnitOfWork.SaveChangesAsync();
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
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Lý do từ chối (reason) là bắt buộc.");

            var db = UnitOfWork.DbContext;
            var entity = await db.Requests
                .Include(r => r.Sessions)
                .FirstOrDefaultAsync(r => r.RequestId == id);

            if (entity == null)
                return null;

            if (entity.Status != (short)RequestStatus.Pending)
                throw new ArgumentException(
                    "Chỉ có thể từ chối yêu cầu đang ở trạng thái Pending.");

            entity.Status = (short)RequestStatus.Rejected;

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
                var memberExists = await UnitOfWork.DbContext.Members
                    .AsNoTracking()
                    .AnyAsync(m => m.MemberId == approvedByMemberId.Value);
                if (!memberExists)
                    throw new ArgumentException($"Member với Id {approvedByMemberId} không tồn tại.");
            }
            entity.ApprovedByMemberId = approvedByMemberId; // Người duyệt/từ chối
            entity.UpdatedAt = VietnamTimeHelper.Now();

            await using var transaction =
                await UnitOfWork.DbContext.Database.BeginTransactionAsync();

            try
            {
                UnitOfWork.RequestRepository.Update(entity);
                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return _mapper.Map<RequestBM>(entity);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

    }
}
