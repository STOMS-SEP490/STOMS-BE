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
    public class CourseRepository : EntityRepository<Course>, ICourseRepository
    {
        private readonly STOMSContext _dbContext;

        public CourseRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<Course> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Courses
                .Include(x => x.CourseSubjects)
                    .ThenInclude(cs => cs.Subject)
                        .ThenInclude(s => s.SubjectSessions)
                .Include(x => x.Requests)
                .FirstOrDefaultAsync(x => x.CourseId == id);
        }

        public override async Task<(IReadOnlyList<Course> Items, int Total)>
    GetPagedWithDetailsAsync(
        Course? filter,
        int pageNumber,
        int pageSize)
        {
            var query = _dbContext.Courses
                .AsNoTracking()
                .Include(x => x.Requests)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo CourseId
                if (filter.CourseId > 0)
                {
                    query = query.Where(x =>
                        x.CourseId == filter.CourseId);
                }

                // Filter theo CourseCode
                if (!string.IsNullOrWhiteSpace(filter.CourseCode))
                {
                    query = query.Where(x =>
                        x.CourseCode.ToLower()
                        .Contains(filter.CourseCode.ToLower()));
                }

                // Filter theo CourseName
                if (!string.IsNullOrWhiteSpace(filter.CourseName))
                {
                    query = query.Where(x =>
                        x.CourseName.ToLower()
                        .Contains(filter.CourseName.ToLower()));
                }

                // Filter theo Status
                if (filter.IsActive)
                {
                    query = query.Where(x => x.IsActive);
                }

                // Filter theo UpdatedAt
                if (filter.UpdatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.UpdatedAt.HasValue &&
                        x.UpdatedAt.Value.Date ==
                        filter.UpdatedAt.Value.Date);
                }
            }

            // Tổng record
            var total = await query.CountAsync();

            // Paging + sort mới nhất update
            var items = await query
                .OrderByDescending(x => x.UpdatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<(IReadOnlyList<Course> Items, int Total)> GetPagedWithDetailsAsync(
          Course? filter,
          bool? isActiveFilter,
          int pageNumber,
          int pageSize)
        {
            var query = _dbContext.Courses
                .AsNoTracking()
                .Include(x => x.Requests)
                .AsQueryable();

            if (filter != null)
            {
                // Filter theo CourseId
                if (filter.CourseId > 0)
                {
                    query = query.Where(x =>
                        x.CourseId == filter.CourseId);
                }

                // Filter theo CourseCode
                if (!string.IsNullOrWhiteSpace(filter.CourseCode))
                {
                    query = query.Where(x =>
                        x.CourseCode.ToLower()
                        .Contains(filter.CourseCode.ToLower()));
                }

                // Filter theo CourseName
                if (!string.IsNullOrWhiteSpace(filter.CourseName))
                {
                    query = query.Where(x =>
                        x.CourseName.ToLower()
                        .Contains(filter.CourseName.ToLower()));
                }

               

                // Filter theo UpdatedAt
                if (filter.UpdatedAt.HasValue)
                {
                    query = query.Where(x =>
                        x.UpdatedAt.HasValue &&
                        x.UpdatedAt.Value.Date ==
                        filter.UpdatedAt.Value.Date);
                }
            }
            // Filter theo Status
            if (isActiveFilter.HasValue)
            {
                query = query.Where(x => x.IsActive == isActiveFilter.Value);
            }

            // Tổng record
            var total = await query.CountAsync();

            // Paging + sort mới nhất update
            var items = await query
                .OrderByDescending(x => x.UpdatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<bool> IsCourseCodeDuplicateAsync(string courseCode, long? excludeId = null)
        {
            var query = _dbContext.Courses.AsQueryable();

            // Exclude chính nó khi update
            if (excludeId.HasValue)
                query = query.Where(x => x.CourseId != excludeId.Value);

            return await query.AnyAsync(x => x.CourseCode == courseCode);
        }
    }
}
