using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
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
            entity.RequestCode = await GenerateRequestCodeAsync(model);
            entity.SessionsRequired = model.Sessions.Count;
            entity.Sessions = new List<Session>();

            foreach (var s in model.Sessions)
            {
                if (s.EndAt <= s.StartAt)
                    throw new ArgumentException($"Phiên {s.SessionNo}: Giờ kết thúc phải sau giờ bắt đầu.");

                var sessionStatus = s.Status;

                entity.Sessions.Add(new Session
                {
                    SessionNo = s.SessionNo,
                    StartAt = s.StartAt,
                    EndAt = s.EndAt,
                    Notes = s.Notes,
                    Status = (short)sessionStatus,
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
                        UploadedAt = DateTime.Now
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
            entity.UpdatedAt = DateTime.Now;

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
            var repo = UnitOfWork.RequestRepository;
            var entity = await repo.GetByIdAsync(id, trackChanges: true);

            if (entity == null)
                return null;

            if (entity.Status == (short)RequestStatus.Completed)
                throw new ArgumentException(
                    "Không thể chỉnh sửa yêu cầu đã hoàn thành.");

            _mapper.Map(model, entity);
            entity.Status = (short)RequestStatus.Pending;
            entity.ApprovedAt = null;
            entity.ApprovedByMemberId = null;
            entity.UpdatedAt = DateTime.Now;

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

        public async Task<RequestBM?> ApproveAsync(long id, long? approvedByMemberId = null)
        {
            var entity = await UnitOfWork.DbContext.Requests
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.TeamSessions)
                .FirstOrDefaultAsync(r => r.RequestId == id);

            if (entity == null)
                return null;

            var sessionWithoutTeam = entity.Sessions?
                .FirstOrDefault(s => s.TeamSessions == null || !s.TeamSessions.Any());

            if (sessionWithoutTeam != null)
                throw new ArgumentException(
                    "Phải gán đội cho tất cả các phiên trước khi duyệt.");

            entity.Status = (short)RequestStatus.Approved;
            entity.ApprovedAt = DateTime.Now;

            if (approvedByMemberId.HasValue)
            {
                var memberExists = await UnitOfWork.DbContext.Members
                    .AsNoTracking()
                    .AnyAsync(m => m.MemberId == approvedByMemberId.Value);
                if (!memberExists)
                    throw new ArgumentException($"Member với Id {approvedByMemberId} không tồn tại.");
            }
            entity.ApprovedByMemberId = approvedByMemberId;
            entity.UpdatedAt = DateTime.Now;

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

        public async Task<RequestBM?> RejectAsync(long id, string? reason = null, long? approvedByMemberId = null)
        {
            var repo = UnitOfWork.RequestRepository;
            var entity = await repo.GetByIdAsync(id, trackChanges: true);

            if (entity == null)
                return null;

            if (entity.Status != (short)RequestStatus.Pending)
                throw new ArgumentException(
                    "Chỉ có thể từ chối yêu cầu đang ở trạng thái Pending.");

            entity.Status = (short)RequestStatus.Rejected;
            if (!string.IsNullOrWhiteSpace(reason))
                entity.Reason = reason;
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
            entity.UpdatedAt = DateTime.Now;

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

    }
}
