using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ISessionRepository : IEntityRepository<Session>
    {
        Task<Session?> GetByIdAsync(long sessionId);
        Task<List<Session>> GetByIdsAsync(List<long> ids);
        Task<List<Session>> GetByReservationIdAsync(long reservationId);
    }
}
