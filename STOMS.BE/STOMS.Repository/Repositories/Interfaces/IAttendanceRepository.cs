using Microsoft.EntityFrameworkCore;
using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface IAttendanceRepository : IEntityRepository<Attendance>
    {
        Task<bool> HasCompletedAttendanceAsync(long sessionId, long memberId);

        Task DeleteByMemberAndSessionAsync(long memberId, long sessionId);
        Task<bool> HasAttendanceInCompletedSessionAsync(long memberId, long requestId);

        Task<List<Attendance>> GetBySessionIdAsync(long sessionId);

        void DeleteRange(IEnumerable<Attendance> attendances);

        Task<List<Attendance>> GetAttendancesBySessionAndTeamAsync(long sessionId, long teamId);
    }
}
