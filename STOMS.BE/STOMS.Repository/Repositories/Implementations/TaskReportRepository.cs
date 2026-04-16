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
    public class TaskReportRepository : EntityRepository<TaskReport>, ITaskReportRepository
    {
        private readonly STOMSContext _dbContext;

        public TaskReportRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<TaskReport> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.TaskReports
                .AsNoTracking()
                .Include(x => x.Session)
                .Include(x => x.Member)
                    .ThenInclude(m => m.User)
                .Include(x => x.Request)
                .Include(x => x.Expenses)
                    .ThenInclude(e => e.ApprovedByMember)
                        .ThenInclude(m => m.User)
                .FirstOrDefaultAsync(x => x.TaskReportId == id);
        }

        public async Task<(IReadOnlyList<TaskReport> Items, int Total)>
        GetPagedWithDetailsAsync(
    TaskReport? filter,
    DateTime? start,
    DateTime? end,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.TaskReports
                .AsNoTracking()
                .Include(x => x.Member)
                .Include(x => x.Session)
                .ThenInclude(x => x.SubjectSession)
                .Include(x => x.Session)
                .ThenInclude(x => x.EventSession)
                .Include(x => x.Request)
                .Include(x => x.Expenses)
                .AsQueryable();

            if (filter != null)
            {
                // ===== TaskReportId =====
                if (filter.TaskReportId > 0)
                {
                    query = query.Where(x =>
                        x.TaskReportId ==
                        filter.TaskReportId);
                }

                // ===== MemberId =====
                if (filter.MemberId.HasValue &&
                    filter.MemberId > 0)
                {
                    query = query.Where(x =>
                        x.MemberId ==
                        filter.MemberId);
                }

                // ===== RequestId =====
                if (filter.RequestId > 0)
                {
                    query = query.Where(x =>
                        x.RequestId ==
                        filter.RequestId);
                }

                // ===== SessionId =====
                if (filter.SessionId.HasValue &&
                    filter.SessionId > 0)
                {
                    query = query.Where(x =>
                        x.SessionId ==
                        filter.SessionId);
                }

                // ===== Title =====
                if (!string.IsNullOrWhiteSpace(
                        filter.Title))
                {
                    query = query.Where(x =>
                        x.Title.ToLower()
                            .Contains(
                                filter.Title.ToLower()));
                }

                // ===== Description =====
                if (!string.IsNullOrWhiteSpace(
                        filter.Description))
                {
                    query = query.Where(x =>
                        x.Description.ToLower()
                            .Contains(
                                filter.Description.ToLower()));
                }

                // ===== StartAt =====
                if (filter.StartAt.HasValue)
                {
                    query = query.Where(x =>
                        x.StartAt.HasValue &&
                        x.StartAt.Value.Date ==
                        filter.StartAt.Value.Date);
                }

                // ===== EndAt =====
                if (filter.EndAt.HasValue)
                {
                    query = query.Where(x =>
                        x.EndAt.HasValue &&
                        x.EndAt.Value.Date ==
                        filter.EndAt.Value.Date);
                }

                // ===== CreatedAt =====
                //if (filter.CreatedAt.HasValue)
                //{
                //    query = query.Where(x =>
                //        x.CreatedAt.HasValue &&
                //        x.CreatedAt.Value.Date ==
                //        filter.CreatedAt.Value.Date);
                //}

                // ===== FILTER RANGE THEO CreatedAt =====
                if (start.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt >= start);
                }

                if (end.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt <= end);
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

        public async Task<List<TaskReport>> GetTaskReportsForExportAsync(DateTime? startAt, DateTime? endAt)
        {
            var query = _dbContext.TaskReports
                .AsNoTracking()
                .Include(x => x.Member)
                    .ThenInclude(m => m.User)
                    .ThenInclude(u => u.Role)
                .Include(x => x.Member)
                    .ThenInclude(m => m.Team)
                .Include(x => x.Request)
                .Include(x => x.Session)
                .Include(x => x.Expenses)
                    .ThenInclude(e => e.ApprovedByMember)
                .OrderBy(x => x.Request.RequestCode)
                    .ThenBy(x => x.SessionId)
                    .ThenBy(x => x.CreatedAt)
                .AsQueryable();

            if (startAt.HasValue)
                query = query.Where(x => x.CreatedAt >= startAt.Value);

            if (endAt.HasValue)
                query = query.Where(x => x.CreatedAt < endAt.Value.AddDays(1));

            return await query.ToListAsync();
        }
    }
}
