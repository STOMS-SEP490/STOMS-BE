using AutoMapper;
using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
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

        public override async Task<EventBM> CreateAsync(EventBM model)
        {
            // Đồng bộ: tạo mới luôn IsActive = true
            model.IsActive = true;

            if (!string.IsNullOrWhiteSpace(model.EventCode) &&
                await UnitOfWork.DbContext.Events.AnyAsync(e => e.EventCode == model.EventCode))
                throw new ArgumentException("EventCode đã tồn tại");

            var sessions = model.EventSessions?.ToList();
            if (sessions == null || sessions.Count == 0)
                throw new ArgumentException("EventSessions là bắt buộc");

            await using var transaction = await UnitOfWork.DbContext.Database.BeginTransactionAsync();
            try
            {
                // Tạo event trước, không kèm navigation
                model.EventSessions = null;
                var created = await base.CreateAsync(model);
                if (created == null)
                    return null;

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
                    await UnitOfWork.EventSessionRepository.AddAsync(entity);
                }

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

        public async Task<EventBM> DeactivateAsync(long id)
        {
            if (await UnitOfWork.RequestRepository.HasAnySessionByEventIdAsync(id))
                throw new ArgumentException("Sự kiện đã được thực hiện ở các tiết học rồi. Không thể vô hiệu hóa.");

            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            existing.IsActive = false;
            existing.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(id, includeDetails: true);
        }

        public async Task<EventBM> ActivateAsync(long id)
        {
            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            existing.IsActive = true;
            existing.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(id, includeDetails: true);
        }

        public override async Task<EventBM> UpdateAsync(long id, EventBM model)
        {
            if (await UnitOfWork.RequestRepository.ExistsByEventIdAsync(id))
                throw new ArgumentException("Sự kiện đã được thực hiện ở các yêu cầu. Vui lòng tạo sự kiện mới.");

            var existing = await GetRepository().GetByIdAsync(id, trackChanges: true);
            if (existing == null)
                return default;

            if (!string.IsNullOrWhiteSpace(model.EventCode))
                existing.EventCode = model.EventCode;
            if (!string.IsNullOrWhiteSpace(model.EventName))
                existing.EventName = model.EventName;
            existing.Description = model.Description;
            // Duration, NumberOfSession do DB tự tính — không cập nhật khi update

            existing.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
            GetRepository().Update(existing);
            await UnitOfWork.SaveChangesAsync();
            return await GetByIdAsync(id, includeDetails: true);
        }
    }
}
