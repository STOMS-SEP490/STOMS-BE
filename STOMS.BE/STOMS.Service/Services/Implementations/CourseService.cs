using AutoMapper;
using Microsoft.EntityFrameworkCore;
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

        public async Task<CourseBM> CreateAsync(CourseBM model, long CurrentUserId)
        {
            if (model == null)
                throw new ArgumentException("Vui lòng điền đầy đủ tất cả thông tin.");

            var courseSubjects = model.CourseSubjects?.ToList();
            model.CourseSubjects = null;
            // Đồng bộ: tạo mới luôn IsActive = true
            model.IsActive = true;
            model.CourseCode = model.CourseCode?.Trim();
            model.CourseName = model.CourseName?.Trim();
            model.Description = model.Description?.Trim();
            if (string.IsNullOrWhiteSpace(model.CourseCode))
                throw new ArgumentException("Mã khung chương trình không được để trống");

            if (string.IsNullOrWhiteSpace(model.CourseName))
                throw new ArgumentException("Tên khung chương trình không được để trống");

            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Mô tả không được để trống.");

            // ===== LENGTH VALIDATION =====
            // Theo DB: CourseCode varchar(50)
            if (model.CourseCode.Length > 50)
                throw new ArgumentException("Mã khung chương trình không được vượt quá 50 ký tự");

            // Theo bảng test: CourseName max length = 200
            if (model.CourseName.Length > 200)
                throw new ArgumentException("Tên khung chương trình không được vượt quá 200 ký tự");

            if (courseSubjects == null || courseSubjects.Count == 0)
                throw new ArgumentException("Danh sách môn học là bắt buộc");

            if (await UnitOfWork.CourseRepository.IsCourseCodeDuplicateAsync(model.CourseCode))
            {
                throw new ArgumentException("Mã khung chương trình đã tồn tại");
            }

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
                            throw new ArgumentException($"Id môn học {item.SubjectId} không tồn tại");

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

                var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(CurrentUserId);
                var actorName = member?.FullName ?? "Unknown";

                // Format danh sách subject
                var subjectIds = courseSubjects?.Select(x => x.SubjectId).ToList();
                var subjectText = (subjectIds != null && subjectIds.Any())
                    ? string.Join(", ", subjectIds)
                    : "Không có";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    CurrentUserId,
                    (short)AuditEntityType.Course,
                    "CREATE_COURSE",
                    $"{actorName} đã tạo khung chương trình \"{created.CourseName}\" " +
                    $"(Code: {created.CourseCode}). " +
                    $"SubjectIds: {subjectText}. ",
                    created.CourseId
                );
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

        public async Task<CourseBM> DeactivateAsync(long id, long CurrentUserId)
        {
            if (id <= 0)
                throw new ArgumentException("CourseId không hợp lệ");

            if (await UnitOfWork.RequestRepository.IsCourseInUseAsync(id))
                throw new ArgumentException("Khung chương trình đang được sử dụng. Không thể chuyển trạng thái.");

            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                throw new ArgumentException("Không tìm thấy khung chương trình");
            if (!existing.IsActive)
                return await GetByIdAsync(id, includeDetails: true);

            await using var tran = await UnitOfWork.BeginTransactionAsync();

            try
            {

                existing.IsActive = false;
                existing.UpdatedAt = VietnamTimeHelper.Now();
                GetRepository().Update(existing);
                await UnitOfWork.SaveChangesAsync();

                await UnitOfWork.CourseSubjectRepository.DeactivateAllByCourseIdAsync(id);
                await UnitOfWork.SaveChangesAsync();

                //  Actor
                var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(CurrentUserId);
                var actorName = member?.FullName ?? "Unknown";

                //  Audit
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    CurrentUserId,
                    (short)AuditEntityType.Course,
                    "DEACTIVATE_COURSE",
                    $"{actorName} đã đổi trạng thái hoạt động khung chương trình \"{existing.CourseName}\" " +
                    $"(Code: {existing.CourseCode}). Trạng thái: Hoạt động thành Không hoạt động.",
                    existing.CourseId
                );

                await UnitOfWork.SaveChangesAsync();
                await tran.CommitAsync();

                return await GetByIdAsync(id, includeDetails: true);
            }
            catch
            {
                await tran.RollbackAsync();
                throw;
            }
        }

        public async Task<CourseBM> ActivateAsync(long id, long CurrentUserId)
        {
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                throw new ArgumentException("Không tìm thấy khung chương trình");
            if (existing.IsActive)
                return await GetByIdAsync(id, includeDetails: true);
            await using var tran = await UnitOfWork.BeginTransactionAsync();

            try
            {
                existing.IsActive = true;
                existing.UpdatedAt = VietnamTimeHelper.Now();
                GetRepository().Update(existing);
                await UnitOfWork.SaveChangesAsync();

                await UnitOfWork.CourseSubjectRepository.ActivateAllByCourseIdAsync(id);
                await UnitOfWork.SaveChangesAsync();

                // Actor
                var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(CurrentUserId);
                var actorName = member?.FullName ?? "Unknown";

                // Audit
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    CurrentUserId,
                    (short)AuditEntityType.Course,
                    "ACTIVATE_COURSE",
                    $"{actorName} đã đổi trạng thái hoạt động khung chương trình \"{existing.CourseName}\" " +
                    $"(Code: {existing.CourseCode}). Trạng thái: không hoạt động thành hoạt động. ",
                    existing.CourseId
                );

                await UnitOfWork.SaveChangesAsync();
                await tran.CommitAsync();

                return await GetByIdAsync(id, includeDetails: true);
            }
            catch
            {
                await tran.RollbackAsync();
                throw;
            }
        }

        public async Task<CourseBM> UpdateAsync(long id, CourseBM model, long CurrentUserId)
        {
            if (id <= 0)
                throw new ArgumentException("Id khung chương trình không hợp lệ.");

            if (model == null)
                throw new ArgumentException("Vui lòng điền đầy đủ tất cả thông tin.");

            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                throw new ResourceNotFoundException("Không tìm thấy khung chương trình.");

            if (await UnitOfWork.RequestRepository.ExistsByCourseIdAsync(id))
                throw new ArgumentException("Khung chương trình đã được thực hiện ở các yêu cầu. Vui lòng tạo khung chương trình mới.");

            model.CourseCode = model.CourseCode?.Trim();
            model.CourseName = model.CourseName?.Trim();
            model.Description = model.Description?.Trim();

            if (string.IsNullOrWhiteSpace(model.CourseCode))
                throw new ArgumentException("Mã khung chương trình không được để trống");

            if (string.IsNullOrWhiteSpace(model.CourseName))
                throw new ArgumentException("Tên khung chương trình không được để trống");

            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Mô tả không được để trống.");

            // Theo DB: CourseCode varchar(50)
            if (model.CourseCode.Length > 50)
                throw new ArgumentException("Mã khung chương trình không được vượt quá 50 ký tự");

            // Theo DB: CourseName max length = 200
            if (model.CourseName.Length > 200)
                throw new ArgumentException("Tên khung chương trình không được vượt quá 200 ký tự");

            if (await UnitOfWork.CourseRepository.IsCourseCodeDuplicateAsync(model.CourseCode, id))
            {
                throw new ArgumentException("Mã khung chương trình đã tồn tại");
            }
            // Lưu giá trị cũ
            var oldCode = existing.CourseCode;
            var oldName = existing.CourseName;
            var oldDescription = existing.Description;

            // Apply update (có check null/empty)
            existing.CourseCode = model.CourseCode;
            existing.CourseName = model.CourseName;
            existing.Description = model.Description;
            // Check không có thay đổi
            var changes = new List<string>();

            if (oldCode != existing.CourseCode)
                changes.Add($"CourseCode: \"{oldCode}\" thành \"{existing.CourseCode}\"");

            if (oldName != existing.CourseName)
                changes.Add($"CourseName: \"{oldName}\" thành \"{existing.CourseName}\"");

            if (oldDescription != existing.Description)
                changes.Add($"Description: \"{oldDescription}\" thành \"{existing.Description}\"");

            if (!changes.Any())
                return await GetByIdAsync(id, includeDetails: true);
             // Duration, NumberOfSession do DB tự tính — không cập nhật khi update

            existing.UpdatedAt = VietnamTimeHelper.Now();
            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                GetRepository().Update(existing);
                await UnitOfWork.SaveChangesAsync();

                // Actor
                var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(CurrentUserId);
                var actorName = member?.FullName ?? "Unknown";

                var changeText = string.Join("; ", changes);

                // Audit log
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    CurrentUserId,
                    (short)AuditEntityType.Course,
                    "UPDATE_COURSE",
                    $"{actorName} đã cập nhật thông tin khung chương trình \"{existing.CourseName}\" " +
                    $"(Code: {existing.CourseCode}). Thay đổi: {changeText}.",
                    existing.CourseId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(id, includeDetails: true);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> DeleteAsync(long courseId, long userId)
        {
            var now = VietnamTimeHelper.Now();

            // 1. Check user tồn tại
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            if (member == null)
                throw new ArgumentException("Người dùng không tồn tại.");

            // 2. Check course tồn tại
            var course = await UnitOfWork.CourseRepository.GetByIdAsync(courseId, trackChanges: true);
            if (course == null)
                return false;


            // 4. Check đã được sử dụng chưa (ví dụ: đã có enrollment / assignment / class)
            var isUsed = await UnitOfWork.RequestRepository.ExistsByCourseIdAsync(courseId);

            if (isUsed)
                throw new ArgumentException($"Khung chương trình {courseId} đã được sử dụng. Không thể xóa.");

            // 5. Transaction
            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                // Actor
                var actorName = member.FullName ?? "Unknown";

                // Lưu info phục vụ audit
                var courseName = course.CourseName;

                // 6. Delete
                UnitOfWork.CourseRepository.Delete(course);

                // 7. Audit log
                var description =
                    $"{actorName} đã xóa khung chương trình \"{courseName}\" (CourseId: {courseId}).";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Course,
                    "DELETE_COURSE",
                    description,
                    courseId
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

        public override async Task<PagedResult<CourseBM>> GetPagedFilteredAsync(
          CourseBM filter,
          int pageNumber,
          int pageSize)
        {
            if (pageNumber <= 0) pageNumber = 1;
            if (pageSize <= 0) pageSize = 10;

            var isActiveFilter = filter.IsActive;
            var repositoryFilter = _mapper.Map<Course>(filter);

            var (entities, total) = await UnitOfWork.CourseRepository.GetPagedWithDetailsAsync(
                repositoryFilter,
                isActiveFilter,
                pageNumber,
                pageSize);

            var items = _mapper.Map<IReadOnlyList<CourseBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<CourseBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }
    }
}
