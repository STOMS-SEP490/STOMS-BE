using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface INotificationRepository : IEntityRepository<Notification>
    {
    Task<bool> ExistsByTypeAndMemberIdsAsync(string type, IReadOnlyList<long> memberIds);
        Task<int> MarkAllAsReadAsync(long memberId, DateTime? now);

    }
}
