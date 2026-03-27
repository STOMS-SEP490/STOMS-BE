using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IUserDeviceRepository : IEntityRepository<UserDevice>
    {
        Task<UserDevice?> GetByUserAndDeviceUidAsync(long userId, Guid deviceUid);
        Task<Dictionary<long, List<string>>> GetActiveFcmTokensByUserIdsAsync(List<long> userIds);

    }
}
