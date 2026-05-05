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
    public class CourseSubjectRepository : EntityRepository<CourseSubject>, ICourseSubjectRepository
    {
        private readonly STOMSContext _dbContext;

        public CourseSubjectRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<(IReadOnlyList<CourseSubject> Items, int Total)>
    GetPagedWithDetailsAsync(
        CourseSubject? filter,
        int pageNumber,
        int pageSize)
        {
            var query = _dbContext.CourseSubjects
                .AsNoTracking()
                .Include(x => x.Course)
                .Include(x => x.Subject)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo CourseId
                if (filter.CourseId > 0)
                {
                    query = query.Where(x =>
                        x.CourseId == filter.CourseId);
                }

                // Filter theo SubjectId
                if (filter.SubjectId > 0)
                {
                    query = query.Where(x =>
                        x.SubjectId == filter.SubjectId);
                }

                // Filter theo CreatedAt
                if (filter.CreatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.CreatedAt.HasValue &&
                        x.CreatedAt.Value.Date ==
                        filter.CreatedAt.Value.Date);
                }
            }

            // Tổng record
            var total = await query.CountAsync();

            // Paging
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<int> DeactivateAllBySubjectIdAsync(long subjectId)
        {
            var toDeactivate = await _dbContext.CourseSubjects
                .Where(cs => cs.SubjectId == subjectId && cs.IsActive)
                .ToListAsync();
            foreach (var cs in toDeactivate)
            {
                cs.IsActive = false;
                Update(cs);
            }
            return toDeactivate.Count;
        }

        public async Task<int> ActivateAllBySubjectIdAsync(long subjectId)
        {
            var toActivate = await _dbContext.CourseSubjects
                .Include(cs => cs.Course)
                .Where(cs => cs.SubjectId == subjectId && cs.Course.IsActive && !cs.IsActive)
                .ToListAsync();
            foreach (var cs in toActivate)
            {
                cs.IsActive = true;
                Update(cs);
            }
            return toActivate.Count;
        }

        public async Task<int> DeactivateAllByCourseIdAsync(long courseId)
        {
            var toDeactivate = await _dbContext.CourseSubjects
                .Where(cs => cs.CourseId == courseId && cs.IsActive)
                .ToListAsync();
            foreach (var cs in toDeactivate)
            {
                cs.IsActive = false;
                Update(cs);
            }
            return toDeactivate.Count;
        }

        public async Task<int> ActivateAllByCourseIdAsync(long courseId)
        {
            var toActivate = await _dbContext.CourseSubjects
                .Include(cs => cs.Subject)
                .Where(cs => cs.CourseId == courseId && cs.Subject.IsActive && !cs.IsActive)
                .ToListAsync();
            foreach (var cs in toActivate)
            {
                cs.IsActive = true;
                Update(cs);
            }
            return toActivate.Count;
        }

        public async Task<bool> ExistsByCourseAndSubjectAsync(long courseId, long subjectId)
        {
            return await _dbContext.CourseSubjects
                .AnyAsync(cs => cs.CourseId == courseId && cs.SubjectId == subjectId);
        }

        public async Task<CourseSubject?> GetByCompositeKeyAsync(long courseId, long subjectId, bool trackChanges = false)
        {
            var query = _dbContext.CourseSubjects
                .Where(cs => cs.CourseId == courseId && cs.SubjectId == subjectId);
            if (!trackChanges)
                query = query.AsNoTracking();
            return await query.FirstOrDefaultAsync();
        }

        public async Task<IReadOnlyList<CourseSubject>> GetByCourseAndSubjectIdsAsync(long courseId, IEnumerable<long> subjectIds)
        {
            var idList = subjectIds?.Distinct().ToList() ?? new List<long>();
            if (idList.Count == 0)
                return Array.Empty<CourseSubject>();
            return await _dbContext.CourseSubjects
                .Where(cs => cs.CourseId == courseId && idList.Contains(cs.SubjectId))
                .ToListAsync();
        }

        public async Task<CourseSubject?> GetByCompositeKeyWithDetailsAsync(long courseId, long subjectId)
        {
            return await _dbContext.CourseSubjects
                .AsNoTracking()
                .Include(cs => cs.Course)
                .Include(cs => cs.Subject)
                .FirstOrDefaultAsync(cs => cs.CourseId == courseId && cs.SubjectId == subjectId);
        }


        public async Task<int> CountCourseSubjectBySubjectIdAsync(long subjectId)
        {
            return await _dbContext.CourseSubjects
                .AsNoTracking()
                .CountAsync(cs => cs.SubjectId == subjectId);
        }

        public async Task<IReadOnlyList<long>> GetActiveSubjectIdsByCourseIdAsync(long courseId)
        {
            if (courseId <= 0)
                return Array.Empty<long>();

            return await _dbContext.CourseSubjects
                .AsNoTracking()
                .Where(cs => cs.CourseId == courseId && cs.IsActive)
                .Select(cs => cs.SubjectId)
                .Distinct()
                .ToListAsync();
        }

        public async Task<IReadOnlyList<long>> GetAffectedCourseIdsBySubjectIdAsync(long subjectId)
        {
            if (subjectId <= 0)
                return Array.Empty<long>();

            return await _dbContext.CourseSubjects
                .AsNoTracking()
                .Where(cs => cs.SubjectId == subjectId && cs.IsActive)
                .Select(cs => cs.CourseId)
                .Distinct()
                .ToListAsync();
        }

        public async Task<bool> HasActiveSubjectsAsync(long courseId)
        {
            if (courseId <= 0)
                return false;

            return await _dbContext.CourseSubjects
                .AsNoTracking()
                .AnyAsync(cs => cs.CourseId == courseId && cs.IsActive);
        }
    }
}
