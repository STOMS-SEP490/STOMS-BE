using AutoMapper;
using Microsoft.EntityFrameworkCore.Storage;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class CourseSubjectService : CrudService<CourseSubject, CourseSubjectBM>, ICourseSubjectService
    {
        private readonly IMapper _mapper;

        public CourseSubjectService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<CourseSubject> GetRepository()
            => UnitOfWork.CourseSubjectRepository;

        public async Task<IReadOnlyList<CourseSubjectBM>> CreateManyForCourseAsync(long courseId, IEnumerable<long> subjectIds)
        {
            var subjectIdList = subjectIds?.Distinct().ToList() ?? new List<long>();
            if (subjectIdList.Count == 0)
                return Array.Empty<CourseSubjectBM>();

            var courseExists = await UnitOfWork.CourseRepository.GetByIdAsync(courseId) != null;
            if (!courseExists)
                throw new ArgumentException("Course không tồn tại");

            await using IDbContextTransaction transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                var created = new List<CourseSubjectBM>();
                foreach (var subjectId in subjectIdList)
                {
                    var subjectExists = await UnitOfWork.SubjectRepository.GetByIdAsync(subjectId) != null;
                    if (!subjectExists)
                        throw new ArgumentException($"SubjectId {subjectId} không tồn tại");

                    var alreadyExists = await UnitOfWork.CourseSubjectRepository.ExistsByCourseAndSubjectAsync(courseId, subjectId);
                    if (alreadyExists)
                        throw new ArgumentException($"Course đã có SubjectId {subjectId}");

                    var entity = new CourseSubject
                    {
                        CourseId = courseId,
                        SubjectId = subjectId,
                        IsActive = true, // Trigger DB chỉ cộng duration/number_of_session vào course khi is_active = true
                        CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified)
                    };
                    await UnitOfWork.CourseSubjectRepository.AddAsync(entity);
                    created.Add(_mapper.Map<CourseSubjectBM>(entity));
                }

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return created;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> RemoveSubjectFromCourseAsync(long courseId, long subjectId)
        {
            var entity = await UnitOfWork.CourseSubjectRepository.GetByCompositeKeyAsync(courseId, subjectId, trackChanges: true);
            if (entity == null)
                return false;

            GetRepository().Delete(entity);
            await UnitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<int> RemoveSubjectsFromCourseAsync(long courseId, IEnumerable<long> subjectIds)
        {
            var idList = subjectIds?.Distinct().ToList() ?? new List<long>();
            if (idList.Count == 0)
                return 0;

            var toRemove = await UnitOfWork.CourseSubjectRepository.GetByCourseAndSubjectIdsAsync(courseId, idList);
            foreach (var entity in toRemove)
                GetRepository().Delete(entity);
            if (toRemove.Count > 0)
                await UnitOfWork.SaveChangesAsync();
            return toRemove.Count;
        }

        public async Task<CourseSubjectBM> DeactivateAsync(long courseId, long subjectId)
        {
            var existing = await UnitOfWork.CourseSubjectRepository.GetByCompositeKeyAsync(courseId, subjectId, trackChanges: true);
            if (existing == null)
                return default;
            existing.IsActive = false;
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            var updated = await UnitOfWork.CourseSubjectRepository.GetByCompositeKeyWithDetailsAsync(courseId, subjectId);
            return _mapper.Map<CourseSubjectBM>(updated);
        }

        public async Task<CourseSubjectBM> ActivateAsync(long courseId, long subjectId)
        {
            var existing = await UnitOfWork.CourseSubjectRepository.GetByCompositeKeyAsync(courseId, subjectId, trackChanges: true);
            if (existing == null)
                return default;
            existing.IsActive = true;
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            var updated = await UnitOfWork.CourseSubjectRepository.GetByCompositeKeyWithDetailsAsync(courseId, subjectId);
            return _mapper.Map<CourseSubjectBM>(updated);
        }

        public async Task ActivateManyAsync(long courseId, IEnumerable<long> subjectIds)
        {
            var idList = subjectIds?.Distinct().ToList() ?? new List<long>();
            if (idList.Count == 0)
                return;

            var entities = await UnitOfWork.CourseSubjectRepository.GetByCourseAndSubjectIdsAsync(courseId, idList);
            var hasChanges = false;
            foreach (var e in entities)
            {
                if (e.IsActive)
                    continue;

                e.IsActive = true;
                GetRepository().Update(e);
                hasChanges = true;
            }

            if (hasChanges)
                await UnitOfWork.SaveChangesAsync();
        }

        public async Task DeactivateManyAsync(long courseId, IEnumerable<long> subjectIds)
        {
            var idList = subjectIds?.Distinct().ToList() ?? new List<long>();
            if (idList.Count == 0)
                return;

            var entities = await UnitOfWork.CourseSubjectRepository.GetByCourseAndSubjectIdsAsync(courseId, idList);
            var hasChanges = false;
            foreach (var e in entities)
            {
                if (!e.IsActive)
                    continue;

                e.IsActive = false;
                GetRepository().Update(e);
                hasChanges = true;
            }

            if (hasChanges)
                await UnitOfWork.SaveChangesAsync();
        }
    }
}
