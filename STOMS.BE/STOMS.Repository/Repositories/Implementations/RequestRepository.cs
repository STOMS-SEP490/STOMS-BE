using Microsoft.EntityFrameworkCore;
using STOMS.Repository.DBContext;
using STOMS.Repository.Models;
using STOMS.Repository.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Implementations
{
    public class RequestRepository : EntityRepository<Request>, IRequestRepository
    {
        private readonly STOMSContext _dbContext;

        public RequestRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<bool> ExistsByEventIdAsync(long eventId)
            => await _dbContext.Requests.AnyAsync(r => r.EventId == eventId);

        public async Task<bool> ExistsByCourseIdAsync(long courseId)
            => await _dbContext.Requests.AnyAsync(r => r.CourseId == courseId);

        //public async Task<bool> ExistsBySubjectIdAsync(long subjectId)
        //    => await _dbContext.Requests.AnyAsync(r => r.SubjectId == subjectId);

        public async Task<bool> ExistsBySubjectIdAsync(long subjectId)
        {
            if (subjectId <= 0)
                return false;

            return await _dbContext.Requests
                .AnyAsync(r =>
                    // case 1: request dùng trực tiếp subject
                    r.SubjectId == subjectId

                    // case 2: request dùng course mà course chứa subject này
                    || (r.CourseId != null &&
                        r.Course.CourseSubjects.Any(cs => cs.SubjectId == subjectId))
                );
        }

        public async Task<bool> HasAnySessionByEventIdAsync(long eventId)
            => await _dbContext.Requests.AnyAsync(r => r.EventId == eventId && r.Sessions.Any());

        public async Task<bool> HasAnySessionByCourseIdAsync(long courseId)
            => await _dbContext.Requests.AnyAsync(r => r.CourseId == courseId && r.Sessions.Any());

        public async Task<bool> HasAnySessionBySubjectIdAsync(long subjectId)
            => await _dbContext.Requests.AnyAsync(r => r.SubjectId == subjectId && r.Sessions.Any());

        public override async Task<(IReadOnlyList<Request> Items, int Total)>
            GetPagedWithDetailsAsync(
                Request? filter,
                int pageNumber,
                int pageSize)
        {
            return await GetPagedWithDetailsAsync(
                filter,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                pageNumber,
                pageSize);
        }

        public async Task<(IReadOnlyList<Request> Items, int Total)> GetPagedWithDetailsAsync(
            Request? filter,
            bool? isCourseOrSubjectRequest,
            IReadOnlyList<short>? statuses,
            IReadOnlyList<short>? sessionStatuses,
            IReadOnlyList<short>? assignmentStatuses,
            long? teamId,
            long? participatingMemberId,
            bool? isMissingTaskReportForSessionsByMember,
            long? missingTaskReportMemberId,
            bool? isAssignmentApprovalNeeded,
            bool? isNeedingStaffAssignment,
            long? assignedByMemberIdForFilter,
            DateOnly? startAt,
            DateOnly? endAt,
            int pageNumber,
            int pageSize,
            IReadOnlyList<int>? requestTypes = null)
        {
            var query = _dbContext.Requests
                .AsNoTracking()

                // ===== Include navigation =====
                .Include(x => x.Attachments)
                .Include(x => x.Sessions)
                .Include(x => x.TaskReports)

                .AsQueryable();

            if (filter != null)
            {
                // ===== ID =====
                if (filter.RequestId > 0)
                {
                    query = query.Where(x =>
                        x.RequestId == filter.RequestId);
                }

                // ===== ProgramCoordinator =====
                if (filter.ProgramCoordinatorId.HasValue &&
                    filter.ProgramCoordinatorId > 0)
                {
                    query = query.Where(x =>
                        x.ProgramCoordinatorId == filter.ProgramCoordinatorId);
                }

                // ===== Subject =====
                if (filter.SubjectId.HasValue &&
                    filter.SubjectId > 0)
                {
                    query = query.Where(x =>
                        x.SubjectId == filter.SubjectId);
                }

                // ===== Course =====
                if (filter.CourseId.HasValue &&
                    filter.CourseId > 0)
                {
                    query = query.Where(x =>
                        x.CourseId == filter.CourseId);
                }

                // ===== Event =====
                if (filter.EventId.HasValue &&
                    filter.EventId > 0)
                {
                    query = query.Where(x =>
                        x.EventId == filter.EventId);
                }

                // ===== RequestCode =====
                if (!string.IsNullOrWhiteSpace(
                        filter.RequestCode))
                {
                    query = query.Where(x =>
                        x.RequestCode.ToLower()
                        .Contains(
                            filter.RequestCode.ToLower()));
                }

                // ===== RequestName =====
                if (!string.IsNullOrWhiteSpace(
                        filter.RequestName))
                {
                    query = query.Where(x =>
                        x.RequestName.ToLower()
                        .Contains(
                            filter.RequestName.ToLower()));
                }

                // ===== CustomerName =====
                if (!string.IsNullOrWhiteSpace(
                        filter.CustomerName))
                {
                    query = query.Where(x =>
                        x.CustomerName.ToLower()
                        .Contains(
                            filter.CustomerName.ToLower()));
                }

                // ===== Reason =====
                if (!string.IsNullOrWhiteSpace(
                        filter.Reason))
                {
                    query = query.Where(x =>
                        x.Reason.ToLower()
                        .Contains(
                            filter.Reason.ToLower()));
                }

                // ===== Statuses (Multiple) =====
                if (statuses != null && statuses.Any())
                {
                    query = query.Where(x => statuses.Contains(x.Status));
                }
                // Fallback cho trường hợp gọi từ nội bộ dùng Status đơn
                else if (filter.Status > 0)
                {
                    query = query.Where(x =>
                        x.Status == filter.Status);
                }

                // ===== ApprovedBy =====
                if (filter.ApprovedByMemberId.HasValue &&
                    filter.ApprovedByMemberId > 0)
                {
                    query = query.Where(x =>
                        x.ApprovedByMemberId ==
                        filter.ApprovedByMemberId);
                }

                // ===== ApprovedAt =====
                if (filter.ApprovedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.ApprovedAt.HasValue &&
                        x.ApprovedAt.Value.Date ==
                        filter.ApprovedAt.Value.Date);
                }

                // ===== CreatedAt =====
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }

                // ===== UpdatedAt =====
                if (filter.UpdatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.UpdatedAt.HasValue &&
                        x.UpdatedAt.Value.Date ==
                        filter.UpdatedAt.Value.Date);
                }

                // ===== StartAt Range =====
                if (startAt.HasValue)
                {
                    query = query.Where(x => x.StartDate >= startAt);
                }

                if (endAt.HasValue)
                {
                    query = query.Where(x => x.StartDate <= endAt);
                }

            }

            // ===== TeamId =====
            if (teamId.HasValue && teamId.Value > 0)
            {
                query = query.Where(r => r.Sessions.Any(s => s.TeamSessions.Any(ts => ts.TeamId == teamId.Value)));
            }

            // ===== Participating member (Assignments.StaffMemberId) =====
            // Teacher/TA chỉ được xem request có session mà họ tham gia.
            // Quy ước: "tham gia" = đã được gán vào assignment (trừ Cancelled).
            if (participatingMemberId.HasValue && participatingMemberId.Value > 0)
            {
                var memberId = participatingMemberId.Value;
                // Assignments.status (SMALLINT): 4 = Cancelled
                const short cancelled = 4;

                query = query.Where(r =>
                    r.Sessions.Any(s =>
                        s.Assignments.Any(a =>
                            a.StaffMemberId == memberId
                            && a.Status != cancelled)));
            }

            // ===== Session statuses (ít nhất một session khớp) =====
            if (sessionStatuses != null && sessionStatuses.Count > 0)
            {
                query = query.Where(r => r.Sessions.Any(s => sessionStatuses.Contains(s.Status)));
            }

            // ===== Assignment statuses (ít nhất một session có assignment khớp) =====
            if (assignmentStatuses != null && assignmentStatuses.Count > 0)
            {
                query = query.Where(r =>
                    r.Sessions.Any(s =>
                        s.Assignments.Any(a => assignmentStatuses.Contains(a.Status))));
            }

            // ===== Loại request: Subject/Course vs Event =====
            if (isCourseOrSubjectRequest == true)
            {
                query = query.Where(x => x.SubjectId.HasValue || x.CourseId.HasValue);
            }
            else if (isCourseOrSubjectRequest == false)
            {
                query = query.Where(x => x.EventId.HasValue);
            }

            // ===== RequestTypes: 1=Subject, 2=Course, 3=Event =====
            if (requestTypes != null && requestTypes.Count > 0)
            {
                query = query.Where(x =>
                    (requestTypes.Contains(1) && x.SubjectId.HasValue) ||
                    (requestTypes.Contains(2) && x.CourseId.HasValue) ||
                    (requestTypes.Contains(3) && x.EventId.HasValue));
            }

            // ===== Scope by participated sessions for task-report filter =====
            // Nếu FE có truyền IsMissingTaskReportForSessionsByMember (dù true/false) thì các request trả về
            // phải có ít nhất 1 session mà member đó đã tham gia.
            // Quy ước tham gia: có Attendance.MemberId = memberId và CheckoutAt != null.
            if (isMissingTaskReportForSessionsByMember.HasValue &&
                missingTaskReportMemberId.HasValue &&
                missingTaskReportMemberId.Value > 0)
            {
                var memberId = missingTaskReportMemberId.Value;
                query = query.Where(r =>
                    r.Sessions.Any(s =>
                        s.Attendances.Any(a =>
                            a.MemberId == memberId && a.CheckoutAt != null)));
            }

            // ===== Missing TaskReport for member (filter-by-existence) =====
            // Lấy request mà có ít nhất 1 session chưa có TaskReport của member đó.
            if (isMissingTaskReportForSessionsByMember == true &&
                missingTaskReportMemberId.HasValue &&
                missingTaskReportMemberId.Value > 0)
            {
                var memberId = missingTaskReportMemberId.Value;

                query = query.Where(r =>
                    r.Sessions.Any(s =>
                        // respect sessionStatuses if provided
                        (sessionStatuses == null || sessionStatuses.Count == 0 || sessionStatuses.Contains(s.Status))
                        // respect teamId constraint if provided
                        && (!teamId.HasValue || teamId.Value <= 0 || s.TeamSessions.Any(ts => ts.TeamId == teamId.Value))
                        // member must have attended (checkout != null)
                        && s.Attendances.Any(a => a.MemberId == memberId && a.CheckoutAt != null)
                        // missing task report for this member
                        && !s.TaskReports.Any(tr => tr.MemberId == memberId)
                    )
                );
            }

            // ===== Assignment approval needed (pending + has staff member) =====
            // Lấy request mà có ít nhất 1 session có assignment Pending (1) và đã gán StaffMemberId.
            if (isAssignmentApprovalNeeded == true)
            {
                const short pendingAssignmentStatus = 1;

                query = query.Where(r =>
                    r.Sessions.Any(s =>
                        // respect sessionStatuses if provided
                        (sessionStatuses == null || sessionStatuses.Count == 0 || sessionStatuses.Contains(s.Status))
                        // respect teamId constraint if provided
                        && (!teamId.HasValue || teamId.Value <= 0 || s.TeamSessions.Any(ts => ts.TeamId == teamId.Value))
                        && s.Assignments.Any(a => a.Status == pendingAssignmentStatus && a.StaffMemberId != null)
                    )
                );
            }

            // Assignments do token member phân công: (Pending + chưa có StaffMemberId) hoặc Rejected
            if (isNeedingStaffAssignment == true &&
                assignedByMemberIdForFilter.HasValue &&
                assignedByMemberIdForFilter.Value > 0)
            {
                var assignerId = assignedByMemberIdForFilter.Value;
                const short pending = 1;
                const short rejected = 3;

                query = query.Where(r =>
                    r.Sessions.Any(s =>
                        (sessionStatuses == null || sessionStatuses.Count == 0 || sessionStatuses.Contains(s.Status))
                        && (!teamId.HasValue || teamId.Value <= 0 || s.TeamSessions.Any(ts => ts.TeamId == teamId.Value))
                        && s.Assignments.Any(a =>
                            a.AssignedByMemberId == assignerId
                            && (
                                (a.Status == pending && a.StaffMemberId == null)
                                || a.Status == rejected
                            ))
                    )
                );
            }

            // ===== Total =====
            var total = await query.CountAsync();

            // ===== Paging =====
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        /// <summary>
        /// Lấy request theo teamId có phân trang.
        /// Request: chỉ lấy Status = Approved hoặc Assigning (theo bảng Request: 3=APPROVED, 4=ASSIGNING).
        /// Session: chỉ coi request "thuộc team" khi có ít nhất một Session được gán team (TeamSessions)
        /// và Session đó có Status = Approved, Assigning hoặc AssignmentRejected (bảng Session: 2=APPROVED, 4=ASSIGNING, 5=ASSIGNMENT_REJECTED).
        /// Trong response chỉ trả về các Session có status 2, 4, 5 (dùng filtered Include).
        /// </summary>
        public async Task<(IReadOnlyList<Request> Items, int Total)> GetPagedByTeamAsync(
            long teamId,
            int pageNumber,
            int pageSize)
        {
            // Request status (bảng: 1 PENDING, 2 REJECTED, 3 APPROVED, 4 ASSIGNING, 5 PUBLISHED, 6 COMPLETED, 7 CANCELLED)
            const short requestApproved = 3;
            const short requestAssigning = 4;
            // Session status (bảng: 1 PENDING, 2 APPROVED, 3 REJECTED, 4 ASSIGNING, 5 ASSIGNMENT_REJECTED, 6 ASSIGNED, 7 CANCELLED, 8 ONGOING, 9 COMPLETED)
            const short sessionApproved = 2;
            const short sessionAssigning = 4;
            const short sessionAssignmentRejected = 5;

            var allowedRequestStatuses = new[] { requestApproved, requestAssigning };
            var allowedSessionStatuses = new[] { sessionApproved, sessionAssigning, sessionAssignmentRejected };

            var query = _dbContext.Requests
                .AsNoTracking()
                .Include(x => x.Attachments)
                .Include(x => x.Sessions.Where(s => allowedSessionStatuses.Contains(s.Status)))
                    .ThenInclude(s => s.TeamSessions)
                .Include(x => x.TaskReports)
                .Where(r => allowedRequestStatuses.Contains(r.Status)
                    && r.Sessions.Any(s =>
                        allowedSessionStatuses.Contains(s.Status)
                        && s.TeamSessions.Any(ts => ts.TeamId == teamId)));

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public override async Task<Request> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Requests
                .Include(x => x.ProgramCoordinator)
                    .ThenInclude(m => m.User)
                .Include(x => x.Course)
                .Include(x => x.Subject)
                .Include(x => x.Event)
                .Include(x => x.Attachments)
                .Include(x => x.Sessions)
                    .ThenInclude(s => s.TeamSessions)
                        .ThenInclude(ts => ts.Team)
                .Include(x => x.TaskReports)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.RequestId == id);
        }

        public async Task<Request?> GetForUpdateAsync(long id)
        {
            return await _dbContext.Requests
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.TeamSessions)
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.Assignments)
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.Attendances)
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.Contracts)
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.TaskReports)
                .FirstOrDefaultAsync(r => r.RequestId == id);
        }

        public async Task<Request?> GetForApprovalAsync(long id)
        {
            return await _dbContext.Requests
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.TeamSessions)
                        .ThenInclude(ts => ts.Team)
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.Assignments)
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.EventSession)
                        .ThenInclude(es => es.EventSessionTopics)
                .Include(r => r.Sessions)
                    .ThenInclude(s => s.SubjectSession)
                        .ThenInclude(ss => ss.Subject)
                .FirstOrDefaultAsync(r => r.RequestId == id);
        }

        public async Task<Request?> GetForRejectAsync(long id)
        {
            return await _dbContext.Requests
                .Include(r => r.Sessions)
                .FirstOrDefaultAsync(r => r.RequestId == id);
        }

        public async Task<bool> ExistsCodeAsync(string code)
        {
            return await _dbContext.Requests
                .AsNoTracking()
                .AnyAsync(r => r.RequestCode == code);
        }

        public async Task<int> CountByCodePrefixAsync(string prefix)
        {
            return await _dbContext.Requests
                .AsNoTracking()
                .CountAsync(r => r.RequestCode != null && r.RequestCode.StartsWith(prefix));
        }

        public async Task<bool> IsCourseInUseAsync(long courseId)
        {
            return await _dbContext.Requests
                .AnyAsync(r => r.CourseId == courseId &&
                    (r.Status == 1 || // PENDING
                     r.Status == 3 || // APPROVED
                     r.Status == 4 || // ASSIGNING
                     r.Status == 5)); // PUBLISHED
        }

        public async Task<bool> IsEventInUseAsync(long eventId)
        {
            return await _dbContext.Requests
                .AnyAsync(r => r.EventId == eventId &&
                    (r.Status == 1 || // PENDING
                     r.Status == 3 || // APPROVED
                     r.Status == 4 || // ASSIGNING
                     r.Status == 5)); // PUBLISHED
        }

        public async Task<bool> IsSubjectInUseAsync(long subjectId)
        {
            return await _dbContext.Requests
                .AnyAsync(r =>
                    // ===== ĐANG ACTIVE =====
                    (r.Status == 1 ||
                     r.Status == 3 ||
                     r.Status == 4 ||
                     r.Status == 5)

                    &&

                    (
                        // 1. Dùng trực tiếp Subject
                        (r.SubjectId == subjectId && r.Sessions.Any())

                        ||

                        // 2. Dùng qua Course chứa Subject (CourseSubject phải active)
                        (r.CourseId != null &&
                         _dbContext.CourseSubjects
                            .Any(cs => cs.CourseId == r.CourseId && cs.SubjectId == subjectId && cs.IsActive)
                         &&
                         r.Sessions.Any())
                    )
                );
        }

        public async Task<bool> IsEventSessionInUseAsync(long eventSessionId)
        {
            return await _dbContext.Requests.AnyAsync(r =>
                // ===== ĐANG ACTIVE =====
                (r.Status == 1 ||
                 r.Status == 3 ||
                 r.Status == 4 ||
                 r.Status == 5)
                &&
                // ===== DÙNG EVENTSESSION =====
                r.Sessions.Any(s => s.EventSessionId == eventSessionId)
            );
        }

        public async Task<Request?> GetByIdWithSessionsAsync(long requestId)
        {
            return await _dbContext.Requests
                .Include(r => r.Sessions)
                       .ThenInclude(s => s.Assignments)
                .Include(r => r.Sessions)
                       .ThenInclude(s => s.Reservation)
                            .ThenInclude(r => r.EquipmentReservations)
                            .ThenInclude(r => r.Equipment)
                .FirstOrDefaultAsync(r => r.RequestId == requestId);
        }

        public async Task<List<Request>> GetRequestsForExportAsync(DateTime? startAt, DateTime? endAt)
        {
            var query = _dbContext.Requests
                .AsNoTracking()
                .Include(x => x.ProgramCoordinator)
                .Include(x => x.ApprovedByMember)
                .Include(x => x.Sessions)
                .OrderByDescending(x => x.RequestId)
                .AsQueryable();

            if (startAt.HasValue)
                query = query.Where(x => x.CreatedAt >= startAt.Value);

            if (endAt.HasValue)
                query = query.Where(x => x.CreatedAt <= endAt.Value);

            return await query.ToListAsync();
        }
    }
}
