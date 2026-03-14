using AutoMapper;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using STOMS.Repository.UnitOfWork;
using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Helpers;
using STOMS.Service.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Implementations
{
    public class NotificationService : CrudService<Notification, NotificationBM>, INotificationService
    {
        private readonly IMapper _mapper;

        public NotificationService(IUnitOfWork unitOfWork, IMapper mapper)
            : base(unitOfWork, mapper)
        {
            _mapper = mapper;
        }

        protected override IEntityRepository<Notification> GetRepository()
            => UnitOfWork.NotificationRepository;

        public async Task<NotificationBM> MarkAsReadAsync(
            long notificationId,
            long memberId)
        {
            if (notificationId <= 0)
                throw new ArgumentException("NotificationId không hợp lệ.");

            if (memberId <= 0)
                throw new ArgumentException("MemberId không hợp lệ.");

            var repo = UnitOfWork.NotificationRepository;
            var notification = await repo.GetByIdAsync(notificationId, trackChanges: true);
            if (notification == null)
                throw new ArgumentException($"Notification với Id {notificationId} không tồn tại.");

            if (notification.MemberId != memberId)
                throw new UnauthorizedAccessException("Bạn không có quyền cập nhật notification này.");

            if (notification.ReadAt.HasValue)
                return _mapper.Map<NotificationBM>(notification);

            notification.ReadAt = VietnamTimeHelper.Now();
            repo.Update(notification);
            await UnitOfWork.SaveChangesAsync();

            return _mapper.Map<NotificationBM>(notification);
        }
    }
}
