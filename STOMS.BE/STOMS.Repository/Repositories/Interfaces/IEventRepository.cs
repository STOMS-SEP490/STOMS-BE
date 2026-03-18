using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IEventRepository : IEntityRepository<Event>
    {
        Task<bool> IsEventCodeExistAsync(string eventCode, long? excludeId = null);
    }
}
