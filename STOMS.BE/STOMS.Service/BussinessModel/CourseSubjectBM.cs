

namespace STOMS.Service.BussinessModel;

public  class CourseSubjectBM
{
    public long CourseId { get; set; }

    public long SubjectId { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  CourseBM Course { get; set; }

    public  SubjectBM Subject { get; set; }
}