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
            var count = await UnitOfWork.DbContext.Requests
                .AsNoTracking()
                .CountAsync(r => r.RequestCode != null && r.RequestCode.StartsWith(prefix));
            var seq = (count + 1).ToString("D4");

            return prefix + seq;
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

            var entity = _mapper.Map<Request>(model);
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
                    Status = s.Status ?? "Pending",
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

            await UnitOfWork.RequestRepository.AddAsync(entity);
            await UnitOfWork.SaveChangesAsync();

            return _mapper.Map<RequestBM>(entity);
        }

        public async Task<RequestBM?> CancelAsync(long id, string? reason = null)
        {
            var repo = UnitOfWork.RequestRepository;
            var entity = await repo.GetByIdAsync(id, trackChanges: true);

            if (entity == null)
                return null;

            entity.Status = RequestStatus.Canceled;
            if (!string.IsNullOrWhiteSpace(reason))
                entity.Reason = reason;
            entity.UpdatedAt = DateTime.Now;

            repo.Update(entity);
            await UnitOfWork.SaveChangesAsync();

            return _mapper.Map<RequestBM>(entity);
        }

        public override async Task<RequestBM> UpdateAsync(long id, RequestBM model)
        {
            var repo = UnitOfWork.RequestRepository;
            var entity = await repo.GetByIdAsync(id, trackChanges: true);

            if (entity == null)
                return null;

            if (entity.Status == RequestStatus.Completed)
                throw new ArgumentException(
                    "Không thể chỉnh sửa yêu cầu đã hoàn thành.");

            _mapper.Map(model, entity);
            entity.Status = RequestStatus.Pending;
            entity.ApprovedAt = null;
            entity.ApprovedByUserId = null;
            entity.UpdatedAt = DateTime.Now;

            repo.Update(entity);
            await UnitOfWork.SaveChangesAsync();

            return _mapper.Map<RequestBM>(entity);
        }

        public async Task<RequestBM?> ApproveAsync(long id, long? approvedByUserId = null)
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

            entity.Status = RequestStatus.Approved;
            entity.ApprovedAt = DateTime.Now;
            entity.ApprovedByUserId = approvedByUserId;
            entity.UpdatedAt = DateTime.Now;

            UnitOfWork.RequestRepository.Update(entity);
            await UnitOfWork.SaveChangesAsync();

            return _mapper.Map<RequestBM>(entity);
        }
    }
}
