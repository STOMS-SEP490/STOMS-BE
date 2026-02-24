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

                // ===== SalesUser =====
                if (filter.SalesUserId.HasValue &&
                    filter.SalesUserId > 0)
                {
                    query = query.Where(x =>
                        x.SalesUserId == filter.SalesUserId);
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

                // ===== Status / Statuses (multi-select) =====
                if (filter.Statuses != null && filter.Statuses.Count > 0)
                {
                    var statusesLower = filter.Statuses
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .Select(s => s.Trim().ToLower())
                        .ToList();
                    if (statusesLower.Count > 0)
                    {
                        query = query.Where(x =>
                            x.Status != null && statusesLower.Contains(x.Status.ToLower()));
                    }
                }
                else if (!string.IsNullOrWhiteSpace(filter.Status))
                {
                    query = query.Where(x =>
                        x.Status.ToLower() == filter.Status.ToLower());
                }

                // ===== ApprovedBy =====
                if (filter.ApprovedByUserId.HasValue &&
                    filter.ApprovedByUserId > 0)
                {
                    query = query.Where(x =>
                        x.ApprovedByUserId ==
                        filter.ApprovedByUserId);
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
    }
}
