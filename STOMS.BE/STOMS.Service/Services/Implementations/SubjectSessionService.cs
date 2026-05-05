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
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class SubjectSessionService : CrudService<SubjectSession, SubjectSessionBM>, ISubjectSessionService
    {
        private readonly IMapper _mapper;

        public SubjectSessionService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<SubjectSession> GetRepository()
            => UnitOfWork.SubjectSessionRepository;

        public async Task<SubjectSessionBM> CreateAsync(SubjectSessionBM model, long memberId)
        {
            if (model.SubjectId == null || model.SubjectId <= 0)
                throw new ArgumentException("SubjectId là bắt buộc");
            var subject = await UnitOfWork.SubjectRepository.GetByIdAsync(model.SubjectId.Value, trackChanges: true);
            if (subject == null)
                throw new ArgumentException("Subject không tồn tại");

            // ===== CHECK SUBJECT ĐÃ ĐƯỢC DÙNG =====
            if (await UnitOfWork.RequestRepository.ExistsBySubjectIdAsync(model.SubjectId.Value))
                throw new ArgumentException("Môn học đã được thực hiện ở các yêu cầu. Không thể tạo thêm buổi học.");

            model.SessionNo = await UnitOfWork.SubjectSessionRepository.GenerateSessionNoAsync(model.SubjectId.Value, model.SessionNo);

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                model.CreatedAt = VietnamTimeHelper.Now();
                model.UpdatedAt = VietnamTimeHelper.Now();
                var created = await base.CreateAsync(model);
                if (created == null)
                    return default;

                var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
                var actorName = member?.FullName ?? "Unknown";

                // ===== AUDIT LOG =====
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.SubjectSession,
                    "CREATE_SUBJECT_SESSION",
                    $"{actorName} đã tạo session \"{created.Title}\" (Buổi {created.SessionNo}, Duration: {created.Duration}) cho subject {subject.SubjectName} (Id: {subject.SubjectId})",
                    created.SubjectSessionId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(created.SubjectSessionId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
            // Duration và NumberOfSession của Subject do trigger DB tự cập nhật khi INSERT subject_sessions, không cần Update(subject)
        }

        public async Task<SubjectSessionBM> UpdateAsync(long id, SubjectSessionBM model, long memberId)
        {
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            // ===== CHECK SUBJECT ĐÃ ĐƯỢC DÙNG =====
            if (await UnitOfWork.RequestRepository.ExistsBySubjectIdAsync(existing.SubjectId.Value))
                throw new ArgumentException("Môn học đã được thực hiện ở các yêu cầu. Không thể chỉnh sửa buổi học.");

            var changes = new List<string>();

            // ===== TITLE =====
            if (model.Title != null && model.Title != existing.Title)
            {
                changes.Add($"Title: \"{existing.Title}\" → \"{model.Title}\"");
                existing.Title = model.Title;
            }

            // ===== DESCRIPTION =====
            if (model.Description != null && model.Description != existing.Description)
            {
                changes.Add($"Description: {existing.Description} → {model.Description}");
                existing.Description = model.Description;
            }

            // ===== DURATION =====
            if (model.Duration.HasValue && model.Duration != existing.Duration)
            {
                changes.Add($"Duration: {existing.Duration} → {model.Duration}");
                existing.Duration = model.Duration;
            }

            // ===== KHÔNG CÓ THAY ĐỔI =====
            if (changes.Count == 0)
                return await GetByIdAsync(id);

            existing.UpdatedAt = VietnamTimeHelper.Now();

            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();

            // ===== AUDIT LOG =====
            var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
            var actorName = member?.FullName ?? "Unknown";

            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                (short)AuditEntityType.SubjectSession,
                "UPDATE_SUBJECT_SESSION",
                $"{actorName} đã cập nhật subject session: {string.Join(", ", changes)}",
                id
            );

            await UnitOfWork.SaveChangesAsync();

            return await GetByIdAsync(id);
        }

        public async Task<bool> DeleteAsync(long id, long memberId)
        {
            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
                if (existing == null)
                    return false;

                // ===== CHECK SUBJECT ĐÃ ĐƯỢC DÙNG =====
                if (await UnitOfWork.RequestRepository.ExistsBySubjectIdAsync(existing.SubjectId.Value))
                    throw new ArgumentException("Môn học đã được thực hiện ở các yêu cầu. Không thể xóa buổi học.");

                // ===== CHECK PHẢI CÒN ÍT NHẤT 1 SESSION =====
                var sessionCount = await UnitOfWork.SubjectSessionRepository.CountSessionBySubjectIdAsync(existing.SubjectId.Value);
                if (sessionCount <= 1)
                    throw new ArgumentException("Không thể xóa buổi học cuối cùng. Môn học phải có ít nhất một buổi học.");

                // (OPTIONAL - chuẩn hơn nếu bạn có)
                // if (await UnitOfWork.SubjectSessionRepository.IsSessionInUseAsync(id))
                //     throw new ArgumentException("Session đã được sử dụng. Không thể xóa.");

                // ===== DELETE =====
                GetRepository().Delete(existing);
                await UnitOfWork.SaveChangesAsync();

                // ===== AUDIT LOG =====
                var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
                var actorName = member?.FullName ?? "Unknown";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.SubjectSession,
                    "DELETE_SUBJECT_SESSION",
                    $"{actorName} đã xóa session \"{existing.Title}\" (Buổi {existing.SessionNo}) của subjectId {existing.SubjectId}",
                    existing.SubjectSessionId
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
