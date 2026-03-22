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
    public class SubjectSessionRepository : EntityRepository<SubjectSession>, ISubjectSessionRepository
    {
        private readonly STOMSContext _dbContext;

        public SubjectSessionRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<SubjectSession> Items, int Total)>
GetPagedWithDetailsAsync(
    SubjectSession? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.SubjectSessions
                .AsNoTracking()
                .Include(x => x.Subject)
                .Include(x => x.Sessions)

                .AsQueryable();

            if (filter != null)
            {
                // ===== SubjectSessionId =====
                if (filter.SubjectSessionId > 0)
                {
                    query = query.Where(x =>
                        x.SubjectSessionId ==
                        filter.SubjectSessionId);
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

                // ===== SubjectId =====
                if (filter.SubjectId.HasValue &&
                    filter.SubjectId > 0)
                {
                    query = query.Where(x =>
                        x.SubjectId ==
                        filter.SubjectId);
                }

                // ===== Duration =====
                if (filter.Duration.HasValue)
                {
                    query = query.Where(x =>
                        x.Duration ==
                        filter.Duration);
                }

                // ===== SessionNo =====
                if (filter.SessionNo.HasValue &&
                    filter.SessionNo > 0)
                {
                    query = query.Where(x =>
                        x.SessionNo ==
                        filter.SessionNo);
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

        public async Task<IReadOnlyList<SubjectSession>> GetBySubjectOrderedAsync(long subjectId)
        {
            return await _dbContext.SubjectSessions
                .AsNoTracking()
                .Where(ss => ss.SubjectId == subjectId)
                .OrderBy(ss => ss.SessionNo)
                .ToListAsync();
        }

        public async Task<int> CountSessionBySubjectIdAsync(long subjectId)
        {
            return await _dbContext.SubjectSessions
                .AsNoTracking()
                .CountAsync(s => s.SubjectId == subjectId);
        }

        public async Task DeleteAllBySubjectIdAsync(long subjectId)
        {
            var sessions = await _dbContext.SubjectSessions
                .Where(s => s.SubjectId == subjectId)
                .ToListAsync();

            if (sessions.Count == 0)
                return;

            _dbContext.SubjectSessions.RemoveRange(sessions);
        }

        public async Task<int> GenerateSessionNoAsync(long subjectId, int? sessionNo)
        {
            var existingCount = await _dbContext.SubjectSessions
                .CountAsync(s => s.SubjectId == subjectId);

            if (existingCount > 0)
            {
                var maxSessionNo = await _dbContext.SubjectSessions
                    .Where(s => s.SubjectId == subjectId)
                    .MaxAsync(s => (int?)s.SessionNo) ?? 0;

                return maxSessionNo + 1;
            }
            else if (!sessionNo.HasValue || sessionNo <= 0)
            {
                return 1;
            }

            return sessionNo.Value;
        }
    }
}
