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

        public async Task<SubjectBM> CreateAsync(SubjectBM model, long memberId)
        {
            if (model == null)
                throw new ArgumentException("Vui lòng điền đầy đủ tất cả thông tin.");

            // ===== TRIM =====
            model.SubjectCode = model.SubjectCode?.Trim();
            model.SubjectName = model.SubjectName?.Trim();
            model.Description = model.Description?.Trim();

            // ===== REQUIRED =====
            if (string.IsNullOrWhiteSpace(model.SubjectCode))
                throw new ArgumentException("Mã môn học không được để trống");

            if (string.IsNullOrWhiteSpace(model.SubjectName))
                throw new ArgumentException("Tên môn học không được để trống");

            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Mô tả không được để trống.");

            // ===== LENGTH VALIDATION =====
            if (model.SubjectCode.Length > 50)
                throw new ArgumentException("Mã môn học không được vượt quá 50 ký tự");

            if (model.SubjectName.Length > 200)
                throw new ArgumentException("Tên môn học không được vượt quá 200 ký tự");

            if (model.Description.Length > 200)
                throw new ArgumentException("Mô tả không được vượt quá 200 ký tự");
            // Đồng bộ: tạo mới luôn IsActive = true
            model.IsActive = true;
            if (await UnitOfWork.SubjectRepository.IsSubjectCodeExistsAsync(model.SubjectCode))
            {
                throw new ArgumentException("Mã môn học đã tồn tại");
            }

            if (model.TopicId is 0 or null)
                model.TopicId = null;
            else
            {
                var topicExists = await UnitOfWork.TopicRepository.GetByIdAsync(model.TopicId.Value) != null;
                if (!topicExists)
                    throw new ArgumentException("Chủ đề không tồn tại");
            }

            var subjectSessions = model.SubjectSessions?.ToList();
            if (subjectSessions == null || subjectSessions.Count == 0)
                throw new ArgumentException("Danh sách buổi học là bắt buộc");
            // // NumberOfSession do DB tự tính / lấy từ số SubjectSessions, không bắt nhập
            // model.NumberOfSession = subjectSessions.Count;
            foreach (var s in subjectSessions) { 
                if (!s.Duration.HasValue)
                    throw new ArgumentException("Thời lượng buổi học là bắt buộc.");
                if (s.Duration.Value <= TimeSpan.Zero)
                    throw new ArgumentException("Thời lượng buổi học phải lớn hơn 00:00:00.");
            }
            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                model.SubjectSessions = null;
                var created = await base.CreateAsync(model);
                if (created == null)
                    return null;

                var createdSessions = new List<SubjectSession>();

                for (int i = 0; i < subjectSessions.Count; i++)
                {
                    var sessionBm = subjectSessions[i];
                    var session = _mapper.Map<SubjectSession>(sessionBm);

                    session.SubjectId = created.SubjectId;
                    session.SessionNo = session.SessionNo ?? (i + 1);
                    session.Title = string.IsNullOrEmpty(session.Title)
                        ? $"Buổi {session.SessionNo}"
                        : session.Title;

                    await UnitOfWork.SubjectSessionRepository.AddAsync(session);
                    createdSessions.Add(session); // giữ lại entity
                }

                await UnitOfWork.SaveChangesAsync(); // lúc này có SubjectSessionId 

                // ===== AUDIT LOG =====
                var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
                var actorName = member?.FullName ?? "Unknown";

                // 1. Log subject
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Subject,
                    "CREATE_SUBJECT",
                    $"{actorName} đã tạo subject Code: \"{created.SubjectCode}\" (Name: {created.SubjectName})",
                    created.SubjectId
                );

                // 2. Log từng session (dùng SessionId thật)
                foreach (var s in createdSessions)
                {
                    await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                        member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                        (short)AuditEntityType.SubjectSession,
                        "CREATE_SUBJECT_SESSION",
                        $"{actorName} đã tạo session Tilte \"{s.Title}\" (Buổi {s.SessionNo}, Duration: {s.Duration}) cho subject {created.SubjectName}(Id: {created.SubjectId})",
                        s.SubjectSessionId 
                    );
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

        public async Task<SubjectBM> UpdateAsync(long id, SubjectBM model, long memberId)
        {
            if (id <= 0)
                throw new ArgumentException("Id môn học không hợp lệ.");

            if (model == null)
                throw new ArgumentException("Vui lòng điền đầy đủ tất cả thông tin.");

            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                throw new ResourceNotFoundException("Không tìm thấy môn học.");

            // Check đã được dùng trong Request
            if (await UnitOfWork.RequestRepository.ExistsBySubjectIdAsync(id))
                throw new ArgumentException("Môn học đã được thực hiện ở các yêu cầu. Vui lòng tạo môn học mới.");

            model.SubjectCode = model.SubjectCode?.Trim();
            model.SubjectName = model.SubjectName?.Trim();
            model.Description = model.Description?.Trim();

            if (string.IsNullOrWhiteSpace(model.SubjectCode))
                throw new ArgumentException("Mã môn học không được để trống");

            if (string.IsNullOrWhiteSpace(model.SubjectName))
                throw new ArgumentException("Tên môn học không được để trống");

            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Mô tả không được để trống.");

            if (model.SubjectCode.Length > 50)
                throw new ArgumentException("Mã môn học không được vượt quá 50 ký tự");

            if (model.SubjectName.Length > 200)
                throw new ArgumentException("Tên môn học không được vượt quá 200 ký tự");

            if (model.Description.Length > 200)
                throw new ArgumentException("Mô tả không được vượt quá 200 ký tự");


            // ===== VALIDATE SUBJECT CODE =====
            if (!string.IsNullOrWhiteSpace(model.SubjectCode))
            {
                var isDuplicate = await UnitOfWork.SubjectRepository
                    .IsSubjectCodeExistsAsync(model.SubjectCode, id);

                if (isDuplicate)
                    throw new ArgumentException("Mã môn học đã tồn tại");
            }

            // ===== TRACK CHANGES =====
            var changes = new List<string>();

            // SubjectCode
            if (!string.IsNullOrWhiteSpace(model.SubjectCode) &&
                model.SubjectCode != existing.SubjectCode)
            {
                changes.Add($"Mã môn học: \"{existing.SubjectCode}\" thành \"{model.SubjectCode}\"");
                existing.SubjectCode = model.SubjectCode;
            }

            // SubjectName
            if (!string.IsNullOrWhiteSpace(model.SubjectName) &&
                model.SubjectName != existing.SubjectName)
            {
                changes.Add($"Tên môn học: \"{existing.SubjectName}\" thành \"{model.SubjectName}\"");
                existing.SubjectName = model.SubjectName;
            }

            // Description
            if (model.Description != existing.Description)
            {
                changes.Add("Mô tả đã thay đổi");
                existing.Description = model.Description;
            }

            // Topic
            if (model.TopicId is 0 or null)
            {
                if (existing.TopicId != null)
                {
                    changes.Add($"Chủ đề: từ \"{existing.TopicId}\" thành không chọn");
                    existing.TopicId = null;
                }
            }
            else
            {
                var topicExists = await UnitOfWork.TopicRepository.GetByIdAsync(model.TopicId.Value) != null;
                if (!topicExists)
                    throw new ArgumentException("Chủ đề không tồn tại");

                if (existing.TopicId != model.TopicId)
                {
                    changes.Add($"Chủ đề: từ \"{existing.TopicId}\" thành \"{model.TopicId}\"");
                    existing.TopicId = model.TopicId;
                }
            }

            // Không có thay đổi
            if (changes.Count == 0)
                return await GetByIdAsync(id);

            // ===== UPDATE =====
            existing.UpdatedAt = VietnamTimeHelper.Now();
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();

            // ===== AUDIT LOG =====
            var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
            var actorName = member?.FullName ?? "Unknown";

            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                (short)AuditEntityType.Subject,
                "UPDATE_SUBJECT",
                $"{actorName} đã cập nhật môn học (Id: {id}): {string.Join("; ", changes)}",
                id
            );

            await UnitOfWork.SaveChangesAsync();

            return await GetByIdAsync(id);
        }

        public async Task<SubjectBM> DeactivateAsync(long id, long memberId)
        {
            if (id <= 0)
                throw new ArgumentException("Mã môn học không hợp lệ.");

            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;
            if (!existing.IsActive)
            {
                return await GetByIdAsync(id); // đã inactive rồi → bỏ qua, không log
            }
            if (await UnitOfWork.RequestRepository.IsSubjectInUseAsync(id))
                throw new ArgumentException("Môn học đang được thực hiện ở các buổi. Không thể vô hiệu hóa.");

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                // ===== STEP 1: LẤY DANH SÁCH COURSE BỊ ẢNH HƯỞNG =====
                var affectedCourseIds = await UnitOfWork.CourseSubjectRepository.GetAffectedCourseIdsBySubjectIdAsync(id);

                // ===== STEP 2: DEACTIVATE SUBJECT =====
                existing.IsActive = false;
                existing.UpdatedAt = VietnamTimeHelper.Now();
                GetRepository().Update(existing);

                // ===== STEP 3: DEACTIVATE ALL COURSESUBJECT =====
                var affectedCourseSubjects = await UnitOfWork.CourseSubjectRepository.DeactivateAllBySubjectIdAsync(id);

                await UnitOfWork.SaveChangesAsync();

                // ===== STEP 4: CHECK VÀ DEACTIVATE COURSE NẾU CẦN =====
                var deactivatedCourses = new List<long>();
                foreach (var courseId in affectedCourseIds)
                {
                    // Kiểm tra xem Course còn CourseSubject active nào không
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
                            deactivatedCourses.Add(courseId);
                        }
                    }
                }

                await UnitOfWork.SaveChangesAsync();

                // ===== AUDIT LOG =====
                var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
                var actorName = member?.FullName ?? "Unknown";

                var logMessage = $"{actorName} đã vô hiệu hóa subject \"{existing.SubjectName}\" (ID: {existing.SubjectId}), " +
                                $"ảnh hưởng {affectedCourseSubjects} liên kết khóa học";

                if (deactivatedCourses.Count > 0)
                {
                    logMessage += $", tự động vô hiệu hóa {deactivatedCourses.Count} khóa học (IDs: {string.Join(", ", deactivatedCourses)})";
                }

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Subject,
                    "DEACTIVATE_SUBJECT",
                    logMessage,
                    existing.SubjectId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(id);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<SubjectBM> ActivateAsync(long id, long memberId)
        {
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            // Đã active rồi → không cho làm
            if (existing.IsActive)
                return await GetByIdAsync(id);

            existing.IsActive = true;
            existing.UpdatedAt = VietnamTimeHelper.Now();
            GetRepository().Update(existing);

            // Activate tất cả CourseSubject liên quan đến subject này (đồng bộ với DeactivateAsync)
            // await UnitOfWork.CourseSubjectRepository.ActivateAllBySubjectIdAsync(id);

            // ===== AUDIT LOG =====
            var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
            var actorName = member?.FullName ?? "Unknown";

            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                (short)AuditEntityType.Subject,
                "ACTIVATE_SUBJECT",
                $"{actorName} đã kích hoạt subject \"{existing.SubjectName}\" (ID: {existing.SubjectId})",
                existing.SubjectId
            );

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
                    throw new ArgumentException("Chủ đề không tồn tại");
                existing.TopicId = topicId;
            }

            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(subjectId);
        }

        public async Task<bool> DeleteAsync(long id, long memberId)
        {
            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                if (await UnitOfWork.RequestRepository.ExistsBySubjectIdAsync(id))
                    throw new ArgumentException("Môn học đang được sử dụng. Không thể xóa.");

                var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
                if (existing == null)
                    return false;

                // ===== COUNT =====
                var sessionCount = await UnitOfWork.SubjectSessionRepository.CountSessionBySubjectIdAsync(id);
                var courseSubjectCount = await UnitOfWork.CourseSubjectRepository.CountCourseSubjectBySubjectIdAsync(id);

                // ===== STEP 1: DEACTIVATE COURSE SUBJECT =====
                await UnitOfWork.CourseSubjectRepository.DeactivateAllBySubjectIdAsync(id);

                // ===== STEP 2: DELETE SUBJECT SESSION =====
                await UnitOfWork.SubjectSessionRepository.DeleteAllBySubjectIdAsync(id);

                await UnitOfWork.SaveChangesAsync(); //  quan trọng

                // ===== STEP 3: DELETE SUBJECT =====
                GetRepository().Delete(existing);

                await UnitOfWork.SaveChangesAsync();

                // ===== LOG =====
                var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
                var actorName = member?.FullName ?? "Unknown";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Subject,
                    "DELETE_SUBJECT",
                    $"{actorName} đã xóa subject \"{existing.SubjectName}\" (ID: {existing.SubjectId}), " +
                    $"xóa {sessionCount} session và {courseSubjectCount} liên kết course",
                    existing.SubjectId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                // ===== ROLLBACK =====
                await transaction.RollbackAsync();
                throw;
            }
        }

        public override async Task<PagedResult<SubjectBM>> GetPagedFilteredAsync(
          SubjectBM filter,
          int pageNumber,
          int pageSize)
        {
            if (pageNumber <= 0) pageNumber = 1;
            if (pageSize <= 0) pageSize = 10;

            var isActiveFilter = filter.IsActive;
            var repositoryFilter = _mapper.Map<Subject>(filter);
           
            var (entities, total) = await UnitOfWork.SubjectRepository.GetPagedWithDetailsAsync(
                repositoryFilter,
                isActiveFilter,
                pageNumber,
                pageSize);

            var items = _mapper.Map<IReadOnlyList<SubjectBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<SubjectBM>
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
