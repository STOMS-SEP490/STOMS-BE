using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IAuthSessionRepository : IEntityRepository<AuthSession>
    {
        Task<AuthSession?> GetActiveByDeviceAsync(Guid deviceUid, DateTime now);
        Task<AuthSession?> GetActiveByUserAndDeviceAsync(long userId, Guid deviceUid, DateTime now);
        Task<List<AuthSession>> GetAllActiveByUserDeviceIdAsync(long userDeviceId, DateTime now);
    }
}
