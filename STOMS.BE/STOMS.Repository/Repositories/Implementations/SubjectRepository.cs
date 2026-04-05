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
    public class SubjectRepository : EntityRepository<Subject>, ISubjectRepository
    {
        private readonly STOMSContext _dbContext;

        public SubjectRepository(STOMSContext dbContext) : base(dbContext)
        {
            _dbContext = dbContext;
        }

        public override async Task<Subject> GetByIdWithDetailsAsync(long id)
        {
            return await _dbContext.Subjects
                .AsNoTracking()
                .Include(x => x.CourseSubjects)
                                .ThenInclude(x => x.Course)
                .Include(x => x.SubjectSkills)
                    .ThenInclude(ss => ss.Skill)
                .Include(x => x.Topic)
                .Include(x => x.Requests)
                .Include(x => x.SubjectSessions.OrderBy(ss => ss.SessionNo))
                .FirstOrDefaultAsync(x => x.SubjectId == id);
        }

        public override async Task<(IReadOnlyList<Subject> Items, int Total)>
GetPagedWithDetailsAsync(
    Subject? filter,
    int pageNumber,
    int pageSize)
        {
            var query = _dbContext.Subjects
                .AsNoTracking()

                // ===== Include navigation =====
                //.Include(x => x.CourseSubjects)
                //.Include(x => x.SubjectSessions)
                .Include(x => x.SubjectSkills)
                    .ThenInclude(ss => ss.Skill)

                .AsQueryable();

            if (filter != null)
            {
                // ===== SubjectId =====
                if (filter.SubjectId > 0)
                {
                    query = query.Where(x =>
                        x.SubjectId == filter.SubjectId);
                }

                // ===== SubjectCode =====
                if (!string.IsNullOrWhiteSpace(
                        filter.SubjectCode))
                {
                    query = query.Where(x =>
                        x.SubjectCode.ToLower()
                            .Contains(
                                filter.SubjectCode.ToLower()));
                }

                // ===== SubjectName =====
                if (!string.IsNullOrWhiteSpace(
                        filter.SubjectName))
                {
                    query = query.Where(x =>
                        x.SubjectName.ToLower()
                            .Contains(
                                filter.SubjectName.ToLower()));
                }

                // ===== IsActive =====
                //if (filter.IsActive.HasValue)
                //{
                //    query = query.Where(x => x.IsActive == filter.IsActive.Value);
                //}

                // ===== Description =====
                if (!string.IsNullOrWhiteSpace(
                        filter.Description))
                {
                    query = query.Where(x =>
                        x.Description.ToLower()
                            .Contains(
                                filter.Description.ToLower()));
                }

                // ===== TopicId =====
                if (filter.TopicId.HasValue &&
                    filter.TopicId > 0)
                {
                    query = query.Where(x =>
                        x.TopicId == filter.TopicId);
                }

                // ===== NumberOfSession =====
                if (filter.NumberOfSession > 0)
                {
                    query = query.Where(x =>
                        x.NumberOfSession ==
                        filter.NumberOfSession);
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
        public async Task<bool> ExistsByTopicIdAsync(long topicId)
        {
            return await _dbContext.Subjects
                .AsNoTracking()
                .AnyAsync(x => x.TopicId == topicId);
        }

        public async Task<int> DeactivateAllByTopicIdAsync(long topicId)
        {
            var toDeactivate = await _dbContext.Subjects
                .Where(x => x.TopicId == topicId && x.IsActive)
                .ToListAsync();

            foreach (var item in toDeactivate)
            {
                item.IsActive = false;
                Update(item);
            }

            return toDeactivate.Count;
        }

        public async Task<bool> IsSubjectCodeExistsAsync(string subjectCode, long? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(subjectCode))
                return false;

            subjectCode = subjectCode.Trim();

            return await _dbContext.Subjects
                .AsNoTracking()
                .AnyAsync(s =>
                    s.SubjectCode == subjectCode &&
                    (!excludeId.HasValue || s.SubjectId != excludeId.Value)
                );
        }

        public async Task<(IReadOnlyList<Subject> Items, int Total)> GetPagedWithDetailsAsync(
           Subject? filter,
           bool? isActiveFilter,
           int pageNumber,
           int pageSize)
        {
            var query = _dbContext.Subjects
                .AsNoTracking()

                // ===== Include navigation =====
                //.Include(x => x.CourseSubjects)
                //.Include(x => x.SubjectSessions)
                .Include(x => x.SubjectSkills)
                    .ThenInclude(ss => ss.Skill)
                .Include(x => x.Topic)
                .AsQueryable();

            if (filter != null)
            {
                // ===== SubjectId =====
                if (filter.SubjectId > 0)
                {
                    query = query.Where(x =>
                        x.SubjectId == filter.SubjectId);
                }

                // ===== SubjectCode =====
                if (!string.IsNullOrWhiteSpace(
                        filter.SubjectCode))
                {
                    query = query.Where(x =>
                        x.SubjectCode.ToLower()
                            .Contains(
                                filter.SubjectCode.ToLower()));
                }

                // ===== SubjectName =====
                if (!string.IsNullOrWhiteSpace(
                        filter.SubjectName))
                {
                    query = query.Where(x =>
                        x.SubjectName.ToLower()
                            .Contains(
                                filter.SubjectName.ToLower()));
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

                // ===== TopicId =====
                if (filter.TopicId.HasValue &&
                    filter.TopicId > 0)
                {
                    query = query.Where(x =>
                        x.TopicId == filter.TopicId);
                }

                // ===== NumberOfSession =====
                if (filter.NumberOfSession > 0)
                {
                    query = query.Where(x =>
                        x.NumberOfSession ==
                        filter.NumberOfSession);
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
            // ===== IsActive =====
            if (isActiveFilter.HasValue)
            {
                query = query.Where(x => x.IsActive == isActiveFilter.Value);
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
    }
}
