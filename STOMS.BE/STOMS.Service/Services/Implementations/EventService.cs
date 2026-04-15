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
    public class EventService : CrudService<Event, EventBM>, IEventService
    {
        private readonly IMapper _mapper;

        public EventService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Event> GetRepository()
            => UnitOfWork.EventRepository;

        public override async Task<PagedResult<EventBM>> GetPagedFilteredAsync(
            EventBM filter,
            int pageNumber,
            int pageSize)
        {
            if (pageNumber <= 0) pageNumber = 1;
            if (pageSize <= 0) pageSize = 10;

            var isActiveFilter = filter.IsActiveFilter;
            var repositoryFilter = _mapper.Map<Event>(filter);

            var (entities, total) = await UnitOfWork.EventRepository.GetPagedWithDetailsAsync(
                repositoryFilter,
                isActiveFilter,
                pageNumber,
                pageSize);

            var items = _mapper.Map<IReadOnlyList<EventBM>>(entities);
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            return new PagedResult<EventBM>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = totalPages,
                Items = items
            };
        }

        public async Task<EventBM> CreateAsync(EventBM model, long userId)
        {
            if (model == null)
                throw new ArgumentException("Vui lòng điền đầy đủ tất cả thông tin.");

            // Đồng bộ: tạo mới luôn IsActive = true
            model.IsActive = true;

            model.EventCode = model.EventCode?.Trim();
            model.EventName = model.EventName?.Trim();
            model.Description = model.Description?.Trim();

            // ===== REQUIRED =====
            if (string.IsNullOrWhiteSpace(model.EventCode))
                throw new ArgumentException("Mã sự kiện không được để trống");
            if (string.IsNullOrWhiteSpace(model.EventName))
                throw new ArgumentException("Tên sự kiện không được để trống");
            if (string.IsNullOrWhiteSpace(model.Description))
                throw new ArgumentException("Mô tả không được để trống.");

            // ===== LENGTH (DB) =====
            if (model.EventCode.Length > 50)
                throw new ArgumentException("Mã sự kiện không được vượt quá 50 ký tự");
            if (model.EventName.Length > 50)
                throw new ArgumentException("Tên sự kiện không được vượt quá 50 ký tự");

            // ===== VALIDATE EVENT CODE UNIQUE =====
            if (await UnitOfWork.EventRepository.IsEventCodeExistAsync(model.EventCode))
            {
                throw new ArgumentException("Mã sự kiện đã tồn tại");
            }

            // Check user tồn tại
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            if (member == null)
                throw new ArgumentException("Người dùng không tồn tại.");

            var sessions = model.EventSessions?.ToList();
            if (sessions == null || sessions.Count == 0)
                throw new ArgumentException("Danh sách buổi sự kiện là bắt buộc");

            foreach (var s in sessions)
            {
                s.Title = s.Title?.Trim();
                s.Description = s.Description?.Trim();

                if (string.IsNullOrWhiteSpace(s.Description))
                    throw new ArgumentException("Mô tả buổi sự kiện không được để trống.");

                if (!string.IsNullOrWhiteSpace(s.Title) && s.Title.Length > 50)
                    throw new ArgumentException("Tiêu đề buổi sự kiện không được vượt quá 50 ký tự");

                if (s.SessionNo.HasValue && s.SessionNo.Value <= 0)
                    throw new ArgumentException("Số thứ tự buổi (SessionNo) không hợp lệ");

                if (!s.Duration.HasValue)
                    throw new ArgumentException("Thời lượng buổi sự kiện là bắt buộc.");
                if (s.Duration.Value <= TimeSpan.Zero)
                    throw new ArgumentException("Thời lượng buổi sự kiện phải lớn hơn 00:00:00.");
            }

            await using var transaction = await UnitOfWork.BeginTransactionAsync();
            try
            {
                // Tạo event trước, không kèm navigation
                model.EventSessions = null;
                var created = await base.CreateAsync(model);
                if (created == null)
                    return null;
                var sessionInfos = new List<string>();

                // Tạo các EventSession tương ứng
                for (int i = 0; i < sessions.Count; i++)
                {
                    var sessionBm = sessions[i];
                    var entity = _mapper.Map<EventSession>(sessionBm);
                    entity.EventId = created.EventId;
                    if (!entity.SessionNo.HasValue)
                        entity.SessionNo = i + 1;
                    if (string.IsNullOrEmpty(entity.Title))
                        entity.Title = $"Buổi {entity.SessionNo}";

                    sessionInfos.Add($"Buổi {entity.SessionNo}: {entity.Title}");
                    await UnitOfWork.EventSessionRepository.AddAsync(entity);
                }

                // ===== BUILD DESCRIPTION =====
                var sessionInfoText = sessionInfos.Any()
                    ? string.Join("; ", sessionInfos)
                    : "Không có buôi cụ thể";

                var description =
                    $"{member.FullName} đã tạo sự kiện \"{created.EventName}\" " +
                    $"(EventId: {created.EventId}, Code: {created.EventCode}). " +
                    $"Số buổi: {sessions.Count}. " +
                    $"Chi tiết: {sessionInfoText}.";

                // ===== AUDIT =====
                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Event,
                    "CREATE_EVENT",
                    description,
                    created.EventId
                );

                await UnitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return await GetByIdAsync(created.EventId, includeDetails: true);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<EventBM> DeactivateAsync(long id, long userId)
        {
            if (id <= 0)
                throw new ArgumentException("Id sự kiện không hợp lệ.");

            // ===== CHECK USER =====
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            if (member == null)
                throw new ArgumentException("Người dùng không tồn tại.");

            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            // ===== CHECK BUSINESS =====
            if (await UnitOfWork.RequestRepository.IsEventInUseAsync(id))
                throw new ArgumentException("Sự kiện đang được sử dụng. Không thể vô hiệu hóa.");

            // ===== CHECK STATUS (ANTI SPAM LOG) =====
            if (existing.IsActive == false)
                return await GetByIdAsync(id, includeDetails: true);

            // ===== UPDATE =====
            existing.IsActive = false;
            existing.UpdatedAt = VietnamTimeHelper.Now();
            GetRepository().Update(existing);

            // ===== AUDIT LOG =====
            var actorName = member.FullName;

            var description =
                $"{actorName} đã vô hiệu hóa sự kiện \"{existing.EventName}\" " +
                $"(EventId: {existing.EventId}, Code: {existing.EventCode}). " +
                $"Trạng thái: Hoạt động thành Không hoạt động.";

            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                userId,
                (short)AuditEntityType.Event,
                "DEACTIVATE_EVENT",
                description,
                existing.EventId
            );

            // ===== SAVE =====
            await UnitOfWork.SaveChangesAsync();

            return await GetByIdAsync(id, includeDetails: true);
        }

        public async Task<EventBM> ActivateAsync(long id, long userId)
        {
            if (id <= 0)
                throw new ArgumentException("Id sự kiện không hợp lệ.");

            // ===== CHECK USER =====
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            if (member == null)
                throw new ArgumentException("Người dùng không tồn tại.");

            // ===== GET EVENT =====
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            // ===== CHECK STATUS (ANTI SPAM LOG) =====
            if (existing.IsActive == true)
                return await GetByIdAsync(id, includeDetails: true);

            // ===== UPDATE =====
            existing.IsActive = true;
            existing.UpdatedAt = VietnamTimeHelper.Now();
            GetRepository().Update(existing);

            // ===== AUDIT LOG =====
            var actorName = member.FullName;

            var description =
                $"{actorName} đã kích hoạt sự kiện \"{existing.EventName}\" " +
                $"(EventId: {existing.EventId}, Code: {existing.EventCode}). " +
                $"Trạng thái: Không hoạt động thành Hoạt động.";

            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                userId,
                (short)AuditEntityType.Event,
                "ACTIVATE_EVENT",
                description,
                existing.EventId
            );

            await UnitOfWork.SaveChangesAsync();

            return await GetByIdAsync(id, includeDetails: true);
        }
        public async Task<EventBM> UpdateAsync(long id, EventBM model, long userId)
        {
            if (id <= 0)
                throw new ArgumentException("Id sự kiện không hợp lệ.");

            if (model == null)
                throw new ArgumentException("Vui lòng điền đầy đủ tất cả thông tin.");

            // ===== CHECK USER =====
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            if (member == null)
                throw new ArgumentException("Người dùng không tồn tại.");

            // ===== BUSINESS RULE =====
            if (await UnitOfWork.RequestRepository.ExistsByEventIdAsync(id))
                throw new ArgumentException("Sự kiện đã được thực hiện ở các yêu cầu. Vui lòng tạo sự kiện mới.");

            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                throw new ResourceNotFoundException("Không tìm thấy sự kiện.");

            // ===== NORMALIZE =====
            var newCode = model.EventCode?.Trim();
            var newName = model.EventName?.Trim();
            var newDescription = model.Description?.Trim();

            // ===== VALIDATE =====
            if (string.IsNullOrWhiteSpace(newCode))
                throw new ArgumentException("Mã sự kiện không được để trống");
            if (string.IsNullOrWhiteSpace(newName))
                throw new ArgumentException("Tên sự kiện không được để trống");
            if (string.IsNullOrWhiteSpace(newDescription))
                throw new ArgumentException("Mô tả không được để trống.");

            if (newCode.Length > 50)
                throw new ArgumentException("Mã sự kiện không được vượt quá 50 ký tự");
            if (newName.Length > 50)
                throw new ArgumentException("Tên sự kiện không được vượt quá 50 ký tự");

            if (await UnitOfWork.EventRepository.IsEventCodeExistAsync(newCode, id))
                throw new ArgumentException("Mã sự kiện đã tồn tại");

            // ===== BUILD CHANGE LOG =====
            var changes = new List<string>();

            if (!string.Equals(existing.EventCode, newCode, StringComparison.Ordinal))
            {
                changes.Add($"Mã sự kiện: \"{existing.EventCode}\" thành \"{newCode}\"");
                existing.EventCode = newCode;
            }

            if (!string.Equals(existing.EventName, newName, StringComparison.Ordinal))
            {
                changes.Add($"Tên sự kiện: \"{existing.EventName}\" thành \"{newName}\"");
                existing.EventName = newName;
            }

            if (!string.Equals(existing.Description ?? string.Empty, newDescription, StringComparison.Ordinal))
            {
                changes.Add($"Mô tả đã thay đổi");
                existing.Description = newDescription;
            }

            // ===== ANTI SPAM LOG =====
            if (!changes.Any())
                return await GetByIdAsync(id, includeDetails: true);

            // ===== UPDATE =====
            existing.UpdatedAt = VietnamTimeHelper.Now();
            GetRepository().Update(existing);

            // ===== AUDIT LOG =====
            var actorName = member.FullName;

            var description =
                $"{actorName} đã cập nhật sự kiện \"{existing.EventName}\" " +
                $"(EventId: {existing.EventId}, Code: {existing.EventCode}). " +
                $"Thay đổi: {string.Join("; ", changes)}.";

            await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                userId,
                (short)AuditEntityType.Event,
                "UPDATE_EVENT",
                description,
                existing.EventId
            );

            await UnitOfWork.SaveChangesAsync();

            return await GetByIdAsync(id, includeDetails: true);
        }

        public async Task<bool> DeleteAsync(long eventId, long userId)
        {
            var now = VietnamTimeHelper.Now();

            // 1. Check user tồn tại
            var member = await UnitOfWork.MemberRepository.GetByUserIdAsync(userId);
            if (member == null)
                throw new ArgumentException("Người dùng không tồn tại.");

            // 2. Check event tồn tại
            var eventEntity = await UnitOfWork.EventRepository.GetByIdAsync(eventId, trackChanges: true);
            if (eventEntity == null)
                return false;


            // 4. Check đã có request sử dụng event chưa
            var isUsed = await UnitOfWork.RequestRepository.ExistsByEventIdAsync(eventId);

            if (isUsed)
                throw new ArgumentException($"Sự kiện {eventId} đã được sử dụng trong yêu cầu. Không thể xóa.");

            // 5. Transaction
            await using var transaction = await UnitOfWork.BeginTransactionAsync();

            try
            {
                // Actor
                var actorName = member.FullName ?? "Unknown";

                // Lưu thông tin trước khi xóa (phục vụ audit)
                var eventName = eventEntity.EventName;

                // 6. Delete
                UnitOfWork.EventRepository.Delete(eventEntity);

                // 7. Audit log
                var description =
                    $"{actorName} đã xóa sự kiện \"{eventName}\" (EventId: {eventId}).";

                await UnitOfWork.AuditLogRepository.AddAuditLogAsync(
                    userId,
                    (short)AuditEntityType.Event,
                    "DELETE_EVENT",
                    description,
                    eventId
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
