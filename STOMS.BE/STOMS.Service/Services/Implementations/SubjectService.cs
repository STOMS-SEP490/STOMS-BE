using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class SubjectService : CrudService<Subject, SubjectBM>, ISubjectService
    {
        private readonly IMapper _mapper;

        public SubjectService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Subject> GetRepository()
            => UnitOfWork.SubjectRepository;

        public override async Task<SubjectBM> CreateAsync(SubjectBM model)
        {
            // Đồng bộ: tạo mới luôn IsActive = true
            model.IsActive = true;
            if (!string.IsNullOrWhiteSpace(model.SubjectCode) &&
                await UnitOfWork.DbContext.Subjects.AnyAsync(s => s.SubjectCode == model.SubjectCode))
                throw new ArgumentException("SubjectCode đã tồn tại");

            if (model.TopicId is 0 or null)
                model.TopicId = null;
            else
            {
                var topicExists = await UnitOfWork.TopicRepository.GetByIdAsync(model.TopicId.Value) != null;
                if (!topicExists)
                    throw new ArgumentException("Topic không tồn tại");
            }

            var subjectSessions = model.SubjectSessions?.ToList();
            if (subjectSessions == null || subjectSessions.Count == 0)
                throw new ArgumentException("SubjectSessions là bắt buộc");
            // // NumberOfSession do DB tự tính / lấy từ số SubjectSessions, không bắt nhập
            // model.NumberOfSession = subjectSessions.Count;
            foreach (var s in subjectSessions)
                if (!s.Duration.HasValue)
                    throw new ArgumentException("Duration là bắt buộc");

            await using var transaction = await UnitOfWork.DbContext.Database.BeginTransactionAsync();
            try
            {
                model.SubjectSessions = null;
                var created = await base.CreateAsync(model);
                if (created == null)
                    return null;

                for (int i = 0; i < subjectSessions.Count; i++)
                {
                    var sessionBm = subjectSessions[i];
                    var session = _mapper.Map<SubjectSession>(sessionBm);
                    session.SubjectId = created.SubjectId;
                    if (!session.SessionNo.HasValue)
                        session.SessionNo = i + 1;
                    if (string.IsNullOrEmpty(session.Title))
                        session.Title = $"Buổi {session.SessionNo}";
                    await UnitOfWork.SubjectSessionRepository.AddAsync(session);
                }

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return await GetByIdAsync(created.SubjectId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public override async Task<SubjectBM> UpdateAsync(long id, SubjectBM model)
        {
            if (await UnitOfWork.RequestRepository.ExistsBySubjectIdAsync(id))
                throw new ArgumentException("Subject đã được thực hiện ở các yêu cầu. Vui lòng tạo subject mới.");

            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            if (!string.IsNullOrWhiteSpace(model.SubjectCode))
                existing.SubjectCode = model.SubjectCode;
            if (!string.IsNullOrWhiteSpace(model.SubjectName))
                existing.SubjectName = model.SubjectName;
            existing.Description = model.Description;
            if (model.TopicId is 0 or null)
                existing.TopicId = null;
            else
            {
                var topicExists = await UnitOfWork.TopicRepository.GetByIdAsync(model.TopicId.Value) != null;
                if (!topicExists)
                    throw new ArgumentException("Topic không tồn tại");
                existing.TopicId = model.TopicId;
            }
            // Duration, NumberOfSession do DB tự tính — không cập nhật khi update

            existing.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(id);
        }

        public async Task<SubjectBM> DeactivateAsync(long id)
        {
            if (await UnitOfWork.RequestRepository.HasAnySessionBySubjectIdAsync(id))
                throw new ArgumentException("Subject đã được thực hiện ở các session. Không thể deactivate.");

            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            // Deactivate Subject
            existing.IsActive = false;
            existing.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
            GetRepository().Update(existing);

            // Deactivate all CourseSubject (Course–Subject many-to-many) for this subject
            await UnitOfWork.CourseSubjectRepository.DeactivateAllBySubjectIdAsync(id);

            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(id);
        }

        public async Task<SubjectBM> ActivateAsync(long id)
        {
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            existing.IsActive = true;
            existing.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
            GetRepository().Update(existing);

            // Activate tất cả CourseSubject liên quan đến subject này (đồng bộ với DeactivateAsync)
            // await UnitOfWork.CourseSubjectRepository.ActivateAllBySubjectIdAsync(id);

            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(id);
        }

        public async Task<SubjectBM> AssignTopicAsync(long subjectId, long? topicId)
        {
            var existing = await GetRepository().GetByIdAsync(subjectId, trackChanges: true);
            if (existing == null)
                return default;

            if (topicId is null or 0)
            {
                existing.TopicId = null;
            }
            else
            {
                var topicExists = await UnitOfWork.TopicRepository.GetByIdAsync(topicId.Value) != null;
                if (!topicExists)
                    throw new ArgumentException("Topic không tồn tại");
                existing.TopicId = topicId;
            }

            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(subjectId);
        }
    }
}
