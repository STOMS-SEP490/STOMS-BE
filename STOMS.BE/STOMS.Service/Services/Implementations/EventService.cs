using AutoMapper;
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

            var sessions = model.EventSessions?.ToList();
            if (sessions == null || sessions.Count == 0)
                throw new ArgumentException("EventSessions là bắt buộc");

            if (!model.Duration.HasValue)
                throw new ArgumentException("Duration của Event là bắt buộc khi tạo EventSessions");

            // Tổng duration của tất cả EventSession phải bằng Duration của Event
            if (sessions.Any(s => !s.Duration.HasValue))
                throw new ArgumentException("Duration của từng EventSession là bắt buộc");

            var totalDuration = sessions.Aggregate(TimeSpan.Zero,
                (acc, s) => acc + s.Duration!.Value);
            if (totalDuration != model.Duration.Value)
                throw new ArgumentException("Tổng Duration của EventSessions phải bằng Duration của Event");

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
    }
}
