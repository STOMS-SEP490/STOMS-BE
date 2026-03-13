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
    }
}
