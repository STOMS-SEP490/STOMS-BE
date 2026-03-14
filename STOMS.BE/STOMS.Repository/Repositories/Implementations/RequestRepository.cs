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

        public async Task<bool> ExistsBySubjectIdAsync(long subjectId)
            => await _dbContext.Requests.AnyAsync(r => r.SubjectId == subjectId);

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

                // ===== StartDate =====
                if (filter.StartDate != default)
                {
                    query = query.Where(x =>
                        x.StartDate == filter.StartDate);
                }

                // ===== SessionsRequired =====
                if (filter.SessionsRequired > 0)
                {
                    query = query.Where(x =>
                        x.SessionsRequired ==
                        filter.SessionsRequired);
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

                // ===== Note =====
                if (!string.IsNullOrWhiteSpace(
                        filter.Note))
                {
                    query = query.Where(x =>
                        x.Note.ToLower()
                        .Contains(
                            filter.Note.ToLower()));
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

                // ===== Status (SMALLINT enum) =====
                if (filter.Status > 0)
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

        public async Task<(IReadOnlyList<Request> Items, int Total)> GetPagedByTeamAsync(
            long teamId,
            int pageNumber,
            int pageSize)
        {
            var query = _dbContext.Requests
                .AsNoTracking()
                .Include(x => x.Attachments)
                .Include(x => x.Sessions)
                    .ThenInclude(s => s.TeamSessions)
                .Include(x => x.TaskReports)
                .Where(r => r.Sessions.Any(
                    s => s.TeamSessions.Any(ts => ts.TeamId == teamId)));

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
                .Include(x => x.Attachments)
                .Include(x => x.Sessions)
                    .ThenInclude(s => s.TeamSessions)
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
                .Include(r => r.Attachments)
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
    }
}
