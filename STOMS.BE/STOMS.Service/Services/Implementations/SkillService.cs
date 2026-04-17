using AutoMapper;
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
    public class SkillService : CrudService<Skill, SkillBM>, ISkillService
    {
        private readonly IMapper _mapper;

        public SkillService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Skill> GetRepository()
            => UnitOfWork.SkillRepository;

        public override async Task<SkillBM> GetByIdAsync(long id, bool includeDetails = true)
        {
            if (!includeDetails)
                return await base.GetByIdAsync(id, false);

            var entity = await UnitOfWork.SkillRepository.GetByIdWithDetailsAsync(id);
            if (entity == null)
                return default;

            var bm = _mapper.Map<SkillBM>(entity);
            PopulateActiveSkillRelations(bm, entity);
            return bm;
        }

        public override async Task<PagedResult<SkillBM>> GetPagedFilteredAsync(
            SkillBM filter,
            int pageNumber,
            int pageSize)
        {
            var repositoryFilter = _mapper.Map<Skill>(filter);
            var isActiveFilter = filter.IsActive;

            var (entities, total) = await UnitOfWork.SkillRepository.GetPagedWithDetailsAsync(
                repositoryFilter,
                isActiveFilter,
                pageNumber,
                pageSize);

            var items = _mapper.Map<IReadOnlyList<SkillBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<SkillBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }

        private static void PopulateActiveSkillRelations(SkillBM bm, Skill entity)
        {
            bm.MembersWithSkill = entity.MemberSkills
                .Where(ms => ms.IsActive && ms.Member != null)
                .Select(ms => new SkillRelatedMemberBM
                {
                    MemberId = ms.Member.MemberId,
                    FullName = ms.Member.FullName ?? string.Empty,
                    AvatarUrl = ms.Member.AvatarUrl ?? string.Empty,
                    Email = ms.Member.User?.Email ?? string.Empty,
                    RoleName = ms.Member.User?.Role?.RoleName ?? string.Empty
                })
                .OrderBy(m => m.FullName)
                .ToList();

            bm.SubjectsRequiringSkill = entity.SubjectSkills
                .Where(ss => ss.IsActive && ss.Subject != null && ss.Subject.IsActive)
                .Select(ss => new SkillRelatedSubjectBM
                {
                    SubjectId = ss.Subject.SubjectId,
                    SubjectCode = ss.Subject.SubjectCode ?? string.Empty,
                    SubjectName = ss.Subject.SubjectName ?? string.Empty
                })
                .OrderBy(s => s.SubjectCode)
                .ToList();

            bm.EventsRequiringSkill = entity.EventSessionSkills
                .Where(ess => ess.IsActive
                    && ess.EventSession != null
                    && ess.EventSession.Event != null
                    && ess.EventSession.Event.IsActive)
                .Select(ess => ess.EventSession.Event)
                .GroupBy(e => e.EventId)
                .Select(g => g.First())
                .Select(e => new SkillRelatedEventBM
                {
                    EventId = e.EventId,
                    EventCode = e.EventCode ?? string.Empty,
                    EventName = e.EventName ?? string.Empty
                })
                .OrderBy(e => e.EventCode)
                .ToList();
        }

        public override async Task<SkillBM> CreateAsync(SkillBM model)
        {
            var entity = _mapper.Map<Skill>(model);
            entity.IsActive = model.IsActive ?? true;
            await GetRepository().AddAsync(entity);
            await UnitOfWork.SaveChangesAsync();
            return _mapper.Map<SkillBM>(entity);
        }

        public async Task<SkillBM?> ActivateAsync(long id, long memberId)
        {
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                throw new ArgumentException("Skill không tồn tại");

            if (existing.IsActive)
                return await GetByIdAsync(id, includeDetails: true);
            await using var tran = await UnitOfWork.BeginTransactionAsync();

            existing.IsActive = true;
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();

            // ===== Audit log =====
            var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
            var actorName = member?.FullName ?? "Unknown";

            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                (short)AuditEntityType.Skill,
                "ACTIVATE_SKILL",
                $"{actorName} đã kích hoạt skill \"{existing.SkillName}\" (ID: {existing.SkillId})",
                existing.SkillId
            );

            await UnitOfWork.SaveChangesAsync();
            await tran.CommitAsync();
            return await GetByIdAsync(id, includeDetails: true);
        }

        public async Task<SkillBM?> DeactivateAsync(long id, long memberId)
        {
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                throw new ArgumentException("Không tìm thấy skill này");

            // ===== Kiểm tra trạng thái =====
            if (!existing.IsActive)
                return await GetByIdAsync(id, includeDetails: true);

            await using var tran = await UnitOfWork.BeginTransactionAsync();

            // Deactivate Skill
            existing.IsActive = false;
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();

            // ===== Deactivate all related many-to-many =====
            var subjectCount = await UnitOfWork.SubjectSkillRepository.DeactivateAllBySkillIdAsync(id);
            var sessionCount = await UnitOfWork.EventSessionSkillRepository.DeactivateAllBySkillIdAsync(id);
            var memberCount = await UnitOfWork.MemberSkillRepository.DeactivateAllBySkillIdAsync(id);

            // ===== Audit log =====
            var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
            var actorName = member?.FullName ?? "Unknown";

            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                (short)AuditEntityType.Skill,
                "DEACTIVATE_SKILL",
                $"{actorName} đã vô hiệu hóa skill \"{existing.SkillName}\" (ID: {existing.SkillId}), " +
                $"ảnh hưởng: {subjectCount} môn, {sessionCount} sự kiện, {memberCount} thành viên",
                existing.SkillId
            );

            await UnitOfWork.SaveChangesAsync();
            await tran.CommitAsync();
            return await GetByIdAsync(id, includeDetails: true);
        }

        public async Task<SkillBM> CreateAsync(SkillBM model, long memberId)
        {
            // 1. Validate Required + Trim
            if (string.IsNullOrWhiteSpace(model.SkillName))
                throw new ArgumentException("SkillName là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Description là bắt buộc");

            model.SkillName = model.SkillName.Trim();
            model.Description = model.Description.Trim();
            model.IsActive = true;
            model.CreatedAt = VietnamTimeHelper.Now();
           

            // 3. Validate Duplicate (ignore case + trim)
            var exists = await UnitOfWork.SkillRepository.IsSkillNameExistsAsync(model.SkillName);
            if (exists)
                throw new ArgumentException("SkillName đã tồn tại");

            // 4. Transaction
            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                var entity = _mapper.Map<Skill>(model);
                await GetRepository().AddAsync(entity);

                await UnitOfWork.SaveChangesAsync();

                // 5. Audit Log
                var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
                var actorName = member?.FullName ?? "Unknown";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Skill,
                    "CREATE_SKILL",
                    $"{actorName} đã tạo skill \"{entity.SkillName}\" " +
                    $"(ID: {entity.SkillId})",
                    entity.SkillId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(entity.SkillId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<SkillBM> UpdateAsync(long id, SkillBM model, long memberId)
        {
            var existing = await GetRepository().GetByIdAsync(id);
            if (existing == null)
                throw new ArgumentException("Không tìm thấy skill này");

            if (string.IsNullOrWhiteSpace(model.SkillName))
                throw new ArgumentException("SkillName là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Description là bắt buộc");

            model.SkillName = model.SkillName.Trim();
            model.Description = model.Description.Trim();

            var exists = await UnitOfWork.SkillRepository.IsSkillNameExistsAsync(model.SkillName, id);
            if (exists)
                throw new ArgumentException("SkillName đã tồn tại");

            // ===== Kiểm tra có thay đổi gì không =====
            bool hasChanges = existing.SkillName != model.SkillName ||
                              existing.Description != model.Description;

            if (!hasChanges)
                return await GetByIdAsync(existing.SkillId);

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                // Cập nhật các trường
                var oldSkillName = existing.SkillName;
                var oldDescription = existing.Description;

                existing.SkillName = model.SkillName;
                existing.Description = model.Description;

                GetRepository().Update(existing); 
                await UnitOfWork.SaveChangesAsync();

                // ===== Audit log chi tiết =====
                var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
                var actorName = member?.FullName ?? "Unknown";

                var changes = new List<string>();
                if (oldSkillName != existing.SkillName)
                    changes.Add($"SkillName: \"{oldSkillName}\" thành \"{existing.SkillName}\"");
                if (oldDescription != existing.Description)
                    changes.Add($"Description: \"{oldDescription}\" thành \"{existing.Description}\"");

                var changeDescription = $"{actorName} đã cập nhật skill \"{oldSkillName}\" (ID: {existing.SkillId}): {string.Join("; ", changes)}";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Skill,
                    "UPDATE_SKILL",
                    changeDescription,
                    existing.SkillId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdAsync(existing.SkillId);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> DeleteAsync(long skillId, long memberId)
        {
            var existing = await GetRepository().GetByIdAsync(skillId, trackChanges: true);
            if (existing == null)
                throw new ArgumentException("Không tìm thấy skill này");

            // ===== Validate: còn liên quan trong các bảng many-to-many =====
            var membersWithSkill = await UnitOfWork.MemberSkillRepository.CountBySkillIdAsync(skillId);
            var subjectsWithSkill = await UnitOfWork.SubjectSkillRepository.CountBySkillIdAsync(skillId);
            var sessionsWithSkill = await UnitOfWork.EventSessionSkillRepository.CountBySkillIdAsync(skillId);

            var errors = new List<string>();
            if (membersWithSkill > 0)
                errors.Add($"{membersWithSkill} thành viên đang sở hữu skill");
            if (subjectsWithSkill > 0)
                errors.Add($"{subjectsWithSkill} môn học đang sử dụng skill");
            if (sessionsWithSkill > 0)
                errors.Add($"{sessionsWithSkill} session đang sử dụng skill");

            if (errors.Count > 0)
                throw new ArgumentException("Không thể xóa skill: " + string.Join("; ", errors));

            await using var tran = await UnitOfWork.BeginTransactionAsync();

            try
            {
                // Xóa skill
                GetRepository().Delete(existing);
                await UnitOfWork.SaveChangesAsync();

                // ===== Audit log =====
                var member = await UnitOfWork.MemberRepository.GetByIdWithDetailsAsync(memberId);
                var actorName = member?.FullName ?? "Unknown";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    member?.UserId ?? throw new NotFoundException("UserId không tồn tại."),
                    (short)AuditEntityType.Skill,
                    "DELETE_SKILL",
                    $"{actorName} đã xóa skill \"{existing.SkillName}\" (ID: {existing.SkillId})",
                    existing.SkillId
                );

                await UnitOfWork.SaveChangesAsync();
                await tran.CommitAsync();

                return true;
            }
            catch
            {
                await tran.RollbackAsync();
                throw;
            }
        }
    }
}
