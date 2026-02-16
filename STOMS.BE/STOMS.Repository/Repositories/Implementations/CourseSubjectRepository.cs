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

    }
}
