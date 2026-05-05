using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Common;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class EventSessionService : CrudService<EventSession, EventSessionBM>, IEventSessionService
    {
        private readonly IMapper _mapper;

        public EventSessionService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<EventSession> GetRepository()
            => UnitOfWork.EventSessionRepository;

        public override async Task<EventSessionBM> CreateAsync(EventSessionBM model)
        {
            ValidateDuration(model?.Duration);

            if (model?.EventId == null || model.EventId <= 0)
                throw new ArgumentException("Mã sự kiện là bắt buộc");

            var eventEntity = await UnitOfWork.EventRepository.GetByIdAsync(model.EventId.Value);
            if (eventEntity == null)
                throw new ArgumentException("Sự kiện không tồn tại");

            // ===== CHECK EVENT ĐÃ ĐƯỢC DÙNG =====
            if (await UnitOfWork.RequestRepository.IsEventInUseAsync(model.EventId.Value))
                throw new ArgumentException("Sự kiện đã được thực hiện ở các yêu cầu. Không thể tạo thêm buổi.");

            return await base.CreateAsync(model);
        }

        public override async Task<EventSessionBM> UpdateAsync(long id, EventSessionBM model)
        {
            ValidateDuration(model?.Duration);

            var existing = await GetRepository().GetByIdAsync(id);
            if (existing == null)
                return default;

            // ===== CHECK EVENTID =====
            if (!existing.EventId.HasValue || existing.EventId.Value <= 0)
                throw new ArgumentException("Mã sự kiện không hợp lệ");

            // ===== CHECK EVENT ĐÃ ĐƯỢC DÙNG =====
            if (await UnitOfWork.RequestRepository.IsEventInUseAsync(existing.EventId.Value))
                throw new ArgumentException("Sự kiện đã được thực hiện ở các yêu cầu. Không thể chỉnh sửa buổi.");

            return await base.UpdateAsync(id, model);
        }

        public override async Task<bool> DeleteAsync(long id)
        {
            var existing = await GetRepository().GetByIdAsync(id);
            if (existing == null)
                return false;

            // ===== CHECK EVENTID =====
            if (!existing.EventId.HasValue || existing.EventId.Value <= 0)
                throw new ArgumentException("Mã sự kiện không hợp lệ");

            // ===== CHECK EVENT ĐÃ ĐƯỢC DÙNG =====
            if (await UnitOfWork.RequestRepository.IsEventInUseAsync(existing.EventId.Value))
                throw new ArgumentException("Sự kiện đã được thực hiện ở các yêu cầu. Không thể xóa buổi.");

            // ===== CHECK PHẢI CÒN ÍT NHẤT 1 SESSION =====
            var sessionCount = await UnitOfWork.EventSessionRepository.CountSessionByEventIdAsync(existing.EventId.Value);
            if (sessionCount <= 1)
                throw new ArgumentException("Không thể xóa buổi cuối cùng. Sự kiện phải có ít nhất một buổi.");

            return await base.DeleteAsync(id);
        }

        private static void ValidateDuration(TimeSpan? duration)
        {
            if (!duration.HasValue)
                return;

            if (duration.Value <= TimeSpan.Zero)
                throw new ArgumentException("Thời lượng phải lớn hơn 0.");
        }
    }
}
