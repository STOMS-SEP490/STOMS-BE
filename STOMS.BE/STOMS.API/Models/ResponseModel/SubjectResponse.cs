
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class SubjectResponse
{
    public long SubjectId { get; set; }

    public string SubjectCode { get; set; }

    public string SubjectName { get; set; }
    public TimeSpan Duration { get; set; }

    public bool IsActive { get; set; }

    public string Description { get; set; }

    public long? TopicId { get; set; }

    /// <summary>
    /// Tên chủ đề (lấy từ Topic khi GetById includeDetails).
    /// </summary>
    public string TopicName { get; set; }

    public int NumberOfSession { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public IReadOnlyList<CourseSubjectResponse> CourseSubjects { get; set; }
    public IReadOnlyList<SubjectSessionResponse> SubjectSessions { get; set; }

    public IReadOnlyList<SubjectSkillResponse> SubjectSkills { get; set; }

    public IReadOnlyList<RequestScheduleItem> Requests { get; set; }

}