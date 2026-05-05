using AutoMapper;
using Microsoft.EntityFrameworkCore.Storage;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Helpers;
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

            // ===== CHECK COURSE TỒN TẠI =====
            var course = await UnitOfWork.CourseRepository.GetByIdAsync(courseId);
            if (course == null)
                throw new ArgumentException("Chương trình học không tồn tại");

            // ===== CHECK COURSE ĐANG ĐƯỢC SỬ DỤNG =====
            if (await UnitOfWork.RequestRepository.ExistsByCourseIdAsync(courseId))
                throw new ArgumentException("Chương trình học đã được thực hiện ở các yêu cầu. Không thể thêm môn học.");

            await using IDbContextTransaction transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                var created = new List<CourseSubjectBM>();
                foreach (var subjectId in subjectIdList)
                {
                    // ===== CHECK SUBJECT TỒN TẠI =====
                    var subject = await UnitOfWork.SubjectRepository.GetByIdAsync(subjectId);
                    if (subject == null)
                        throw new ArgumentException($"Môn học với mã {subjectId} không tồn tại");

                    var alreadyExists = await UnitOfWork.CourseSubjectRepository.ExistsByCourseAndSubjectAsync(courseId, subjectId);
                    if (alreadyExists)
                        throw new ArgumentException($"Chương trình học đã có môn học mã {subjectId}");

                    // ===== ISACTIVE: CHỈ TRUE KHI CẢ COURSE VÀ SUBJECT ĐỀU ACTIVE =====
                    var isActive = course.IsActive && subject.IsActive;

                    var entity = new CourseSubject
                    {
                        CourseId = courseId,
                        SubjectId = subjectId,
                        IsActive = isActive, // true nếu cả 2 active, false nếu 1 trong 2 không active
                        CreatedAt = VietnamTimeHelper.Now()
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
            // ===== CHECK COURSE ĐANG ĐƯỢC SỬ DỤNG =====
            if (await UnitOfWork.RequestRepository.IsCourseInUseAsync(courseId))
                throw new ArgumentException("Không thể vô hiệu hóa. Chương trình học đang được thực hiện ở các yêu cầu.");

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                var existing = await UnitOfWork.CourseSubjectRepository.GetByCompositeKeyAsync(courseId, subjectId, trackChanges: true);
                if (existing == null)
                    return default;

                existing.IsActive = false;
                GetRepository().Update(existing);
                await UnitOfWork.SaveChangesAsync();

                // ===== CHECK VÀ DEACTIVATE COURSE NẾU CẦN =====
                var hasActiveSubjects = await UnitOfWork.CourseSubjectRepository.HasActiveSubjectsAsync(courseId);
                if (!hasActiveSubjects)
                {
                    // Không còn subject active nào → Deactivate Course
                    var course = await UnitOfWork.CourseRepository.GetByIdAsync(courseId, trackChanges: true);
                    if (course != null && course.IsActive)
                    {
                        course.IsActive = false;
                        course.UpdatedAt = VietnamTimeHelper.Now();
                        UnitOfWork.CourseRepository.Update(course);
                        await UnitOfWork.SaveChangesAsync();
                    }
                }

                await transaction.CommitAsync();

                var updated = await UnitOfWork.CourseSubjectRepository.GetByCompositeKeyWithDetailsAsync(courseId, subjectId);
                return _mapper.Map<CourseSubjectBM>(updated);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<CourseSubjectBM> ActivateAsync(long courseId, long subjectId)
        {
            var existing = await UnitOfWork.CourseSubjectRepository.GetByCompositeKeyAsync(courseId, subjectId, trackChanges: true);
            if (existing == null)
                return default;

            // ===== CHECK COURSE ĐANG ĐƯỢC SỬ DỤNG =====
            if (await UnitOfWork.RequestRepository.IsCourseInUseAsync(courseId))
                throw new ArgumentException("Không thể kích hoạt. Chương trình học đang được thực hiện ở các yêu cầu.");

            // ===== CHECK SUBJECT ĐANG ĐƯỢC SỬ DỤNG =====
            if (await UnitOfWork.RequestRepository.IsSubjectInUseAsync(subjectId))
                throw new ArgumentException("Không thể kích hoạt. Môn học đang được thực hiện ở các yêu cầu.");

            // ===== CHECK COURSE ACTIVE =====
            var course = await UnitOfWork.CourseRepository.GetByIdAsync(courseId);
            if (course == null)
                throw new ArgumentException("Chương trình học không tồn tại");
            if (!course.IsActive)
                throw new ArgumentException("Không thể kích hoạt. Chương trình học không còn hoạt động.");

            // ===== CHECK SUBJECT ACTIVE =====
            var subject = await UnitOfWork.SubjectRepository.GetByIdAsync(subjectId);
            if (subject == null)
                throw new ArgumentException("Môn học không tồn tại");
            if (!subject.IsActive)
                throw new ArgumentException("Không thể kích hoạt. Môn học không còn hoạt động.");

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

            // ===== CHECK COURSE ĐANG ĐƯỢC SỬ DỤNG =====
            if (await UnitOfWork.RequestRepository.IsCourseInUseAsync(courseId))
                throw new ArgumentException("Không thể kích hoạt. Chương trình học đang được thực hiện ở các yêu cầu.");

            // ===== CHECK COURSE ACTIVE =====
            var course = await UnitOfWork.CourseRepository.GetByIdAsync(courseId);
            if (course == null)
                throw new ArgumentException("Chương trình học không tồn tại");
            if (!course.IsActive)
                throw new ArgumentException("Không thể kích hoạt. Chương trình học không còn hoạt động.");

            var entities = await UnitOfWork.CourseSubjectRepository.GetByCourseAndSubjectIdsAsync(courseId, idList);
            var hasChanges = false;
            foreach (var e in entities)
            {
                if (e.IsActive)
                    continue;

                // ===== CHECK SUBJECT ĐANG ĐƯỢC SỬ DỤNG =====
                if (await UnitOfWork.RequestRepository.IsSubjectInUseAsync(e.SubjectId))
                    throw new ArgumentException($"Không thể kích hoạt. Môn học với mã {e.SubjectId} đang được thực hiện ở các yêu cầu.");

                // ===== CHECK SUBJECT ACTIVE =====
                var subject = await UnitOfWork.SubjectRepository.GetByIdAsync(e.SubjectId);
                if (subject == null)
                    throw new ArgumentException($"Môn học với mã {e.SubjectId} không tồn tại");
                if (!subject.IsActive)
                    throw new ArgumentException($"Không thể kích hoạt. Môn học với mã {e.SubjectId} không còn hoạt động.");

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

            // ===== CHECK COURSE ĐANG ĐƯỢC SỬ DỤNG =====
            if (await UnitOfWork.RequestRepository.IsCourseInUseAsync(courseId))
                throw new ArgumentException("Không thể vô hiệu hóa. Chương trình học đang được thực hiện ở các yêu cầu.");

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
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

                // ===== CHECK VÀ DEACTIVATE COURSE NẾU CẦN =====
                var hasActiveSubjects = await UnitOfWork.CourseSubjectRepository.HasActiveSubjectsAsync(courseId);
                if (!hasActiveSubjects)
                {
                    // Không còn subject active nào → Deactivate Course
                    var course = await UnitOfWork.CourseRepository.GetByIdAsync(courseId, trackChanges: true);
                    if (course != null && course.IsActive)
                    {
                        course.IsActive = false;
                        course.UpdatedAt = VietnamTimeHelper.Now();
                        UnitOfWork.CourseRepository.Update(course);
                        await UnitOfWork.SaveChangesAsync();
                    }
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
