using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IEventSessionRepository : IEntityRepository<EventSession>
    {
        Task<IReadOnlyList<EventSession>> GetByEventOrderedAsync(long eventId);
        Task<int> CountSessionByEventIdAsync(long eventId);
    }
}
