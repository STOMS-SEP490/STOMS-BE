using STOMS.Repository.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Repository.Repositories.Interfaces
{
    public interface ICourseSubjectRepository : IEntityRepository<CourseSubject>
    {
        /// <summary>Deactivate tất cả CourseSubject rows của subject (không phụ thuộc Course.IsActive).</summary>
        Task<int> DeactivateAllBySubjectIdAsync(long subjectId);

        /// <summary>Activate CourseSubject rows for the given subject. Chỉ cập nhật những dòng có Course.IsActive = true.</summary>
        Task<int> ActivateAllBySubjectIdAsync(long subjectId);

        /// <summary>Deactivate tất cả CourseSubject rows của course (không phụ thuộc Subject.IsActive).</summary>
        Task<int> DeactivateAllByCourseIdAsync(long courseId);

        /// <summary>Activate CourseSubject rows for the given course. Chỉ cập nhật những dòng có Subject.IsActive = true.</summary>
        Task<int> ActivateAllByCourseIdAsync(long courseId);

        Task<bool> ExistsByCourseAndSubjectAsync(long courseId, long subjectId);

        Task<CourseSubject?> GetByCompositeKeyAsync(long courseId, long subjectId, bool trackChanges = false);

        Task<IReadOnlyList<CourseSubject>> GetByCourseAndSubjectIdsAsync(long courseId, IEnumerable<long> subjectIds);

        Task<CourseSubject?> GetByCompositeKeyWithDetailsAsync(long courseId, long subjectId);

        Task<int> CountCourseSubjectBySubjectIdAsync(long subjectId);

        /// <summary>Lấy danh sách SubjectId (đang active) theo CourseId.</summary>
        Task<IReadOnlyList<long>> GetActiveSubjectIdsByCourseIdAsync(long courseId);

        /// <summary>Lấy danh sách CourseId bị ảnh hưởng khi deactivate một Subject.</summary>
        Task<IReadOnlyList<long>> GetAffectedCourseIdsBySubjectIdAsync(long subjectId);

        /// <summary>Kiểm tra xem Course còn CourseSubject active nào không.</summary>
        Task<bool> HasActiveSubjectsAsync(long courseId);
    }
}
