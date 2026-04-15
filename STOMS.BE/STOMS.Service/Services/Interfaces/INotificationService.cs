using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface INotificationService : ICrudService<NotificationBM>
    {
        Task<NotificationBM> MarkAsReadAsync(
            long notificationId,
            long memberId);

        /// <summary>
        /// Gửi push notification qua FCM cho các memberIds (chỉ gửi nếu user và device active, có FcmToken).
        /// Đồng thời tạo bản ghi Notification trong DB (ReadAt = null).
        /// </summary>
        Task SendPushToMembersAsync(
            IReadOnlyList<long> memberIds,
            string type,
            string title,
            string message);

        Task<int> MarkAllAsReadAsync(long memberId);
        Task NotifyManagersSessionCannotBeAssignedAsync(
            long sessionId,
            string reason,
            long teamLeaderMemberId);
    }
}
