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

        /// <summary>Có ít nhất một bản ghi attendance (MemberId) trong session.</summary>
        Task<bool> HasAttendanceForMemberInSessionAsync(long sessionId, long memberId);

        /// <param name="assignmentStaffTeamId">
        /// Nếu có: chỉ attendance có assignment cùng session, StaffMemberId = MemberId, StaffMember.TeamId khớp.
        /// </param>
        Task<(IReadOnlyList<Attendance> Items, int Total)> GetPagedWithDetailsAsync(
            Attendance? filter,
            int pageNumber,
            int pageSize,
            long? assignmentStaffTeamId);

        Task<List<Attendance>> GetAttendancesForExportAsync(DateTime? startAt, DateTime? endAt);

        /// <summary>
        /// Lấy danh sách attendance record mà memberId có trách nhiệm điểm danh (AttendanceByMemberId = memberId)
        /// trong session đó, kèm thông tin Member (FullName, AvatarUrl).
        /// </summary>
        Task<List<Attendance>> GetCandidatesForFaceRecognitionAsync(long sessionId, long attendanceByMemberId);
    }
}
