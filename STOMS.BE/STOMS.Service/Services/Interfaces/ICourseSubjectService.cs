using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface ICourseSubjectService : ICrudService<CourseSubjectBM>
    {
        Task<IReadOnlyList<CourseSubjectBM>> CreateManyForCourseAsync(long courseId, IEnumerable<long> subjectIds);
        Task<bool> RemoveSubjectFromCourseAsync(long courseId, long subjectId);
        /// <summary>Gỡ từ 1 đến nhiều môn khỏi khóa. Trả về số bản ghi đã xóa.</summary>
        Task<int> RemoveSubjectsFromCourseAsync(long courseId, IEnumerable<long> subjectIds);
        Task<CourseSubjectBM> DeactivateAsync(long courseId, long subjectId);
        Task<CourseSubjectBM> ActivateAsync(long courseId, long subjectId);
        Task ActivateManyAsync(long courseId, IEnumerable<long> subjectIds);
        Task DeactivateManyAsync(long courseId, IEnumerable<long> subjectIds);
    }
}
