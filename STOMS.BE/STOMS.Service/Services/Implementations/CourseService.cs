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
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class CourseService : CrudService<Course, CourseBM>, ICourseService
    {
        private readonly IMapper _mapper;

        public CourseService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Course> GetRepository()
            => UnitOfWork.CourseRepository;

        public override async Task<CourseBM> CreateAsync(CourseBM model)
        {
            var courseSubjects = model.CourseSubjects?.ToList();
            model.CourseSubjects = null;
            // Đồng bộ: tạo mới luôn IsActive = true
            model.IsActive = true;

            await using var transaction = await UnitOfWork.DbContext.Database.BeginTransactionAsync();
            try
            {
                var created = await base.CreateAsync(model);
                if (created == null)
                    return null;

                if (courseSubjects != null && courseSubjects.Count > 0)
                {
                    foreach (var item in courseSubjects)
                    {
                        var subjectExists = await UnitOfWork.SubjectRepository.GetByIdAsync(item.SubjectId) != null;
                        if (!subjectExists)
                            throw new ArgumentException($"SubjectId {item.SubjectId} không tồn tại");

                        var courseSubject = new CourseSubject
                        {
                            CourseId = created.CourseId,
                            SubjectId = item.SubjectId,
                            IsActive = true // Trigger DB chỉ cộng duration/number_of_session vào course khi is_active = true
                        };
                        await UnitOfWork.CourseSubjectRepository.AddAsync(courseSubject);
                    }
                }

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return await GetByIdAsync(created.CourseId, includeDetails: true);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<CourseBM> DeactivateAsync(long id)
        {
            if (await UnitOfWork.RequestRepository.ExistsByCourseIdAsync(id))
                throw new ArgumentException("Course đã được thực hiện ở các session. Không thể deactivate.");

            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            await using var tran = await UnitOfWork.BeginTransactionAsync();

            existing.IsActive = false;
            existing.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();

            await UnitOfWork.CourseSubjectRepository.DeactivateAllByCourseIdAsync(id);
            await UnitOfWork.SaveChangesAsync();

            await tran.CommitAsync();
            return await GetByIdAsync(id, includeDetails: true);
        }

        public async Task<CourseBM> ActivateAsync(long id)
        {
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            await using var tran = await UnitOfWork.BeginTransactionAsync();

            existing.IsActive = true;
            existing.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();

            await UnitOfWork.CourseSubjectRepository.ActivateAllByCourseIdAsync(id);
            await UnitOfWork.SaveChangesAsync();

            await tran.CommitAsync();
            return await GetByIdAsync(id, includeDetails: true);
        }

        public override async Task<CourseBM> UpdateAsync(long id, CourseBM model)
        {
            if (await UnitOfWork.RequestRepository.ExistsByCourseIdAsync(id))
                throw new ArgumentException("Course đã được thực hiện ở các yêu cầu. Vui lòng tạo course mới.");

            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            if (!string.IsNullOrWhiteSpace(model.CourseCode))
                existing.CourseCode = model.CourseCode;
            if (!string.IsNullOrWhiteSpace(model.CourseName))
                existing.CourseName = model.CourseName;
            existing.Description = model.Description;
            // Duration, NumberOfSession do DB tự tính — không cập nhật khi update

            existing.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(id, includeDetails: true);
        }
    }
}
