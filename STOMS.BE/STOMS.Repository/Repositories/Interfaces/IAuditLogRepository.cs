using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IAuditLogRepository : IEntityRepository<AuditLog>
    {
        Task<(IReadOnlyList<AuditLog> Items, int Total)>GetPagedAsync(
            AuditLog? filter,
            DateTime? fromDate,
            DateTime? toDate,
            int pageNumber,
            int pageSize);

        Task AddAuditLogAsync(long userId, short entityType, string action, string description, long? entityId = null);

    }
}
