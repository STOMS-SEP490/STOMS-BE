
using STOMS.Service.Common;

namespace STOMS.Service.BussinessModel;

public  class RequestBM
{
    public long RequestId { get; set; }

    public long? ProgramCoordinatorId { get; set; }

    public long? SubjectId { get; set; }

    public long? CourseId { get; set; }

    public long? EventId { get; set; }

    public DateOnly StartDate { get; set; }

    public int SessionsRequired { get; set; }

    public bool IsContinuous { get; set; }

    public string RequestCode { get; set; }

    public string RequestName { get; set; }

    public string CustomerName { get; set; }

    public string Note { get; set; }

    public string Reason { get; set; }

    public RequestStatus Status { get; set; }

    /// <summary>Filter nhiều status - ưu tiên hơn Status nếu có.</summary>
    public List<RequestStatus>? Statuses { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public  MemberBM ApprovedByMember { get; set; }

    public IReadOnlyList<AttachmentBM> Attachments { get; set; }

    public  CourseBM Course { get; set; }

    public  EventBM Event { get; set; }

    public  MemberBM ProgramCoordinator { get; set; }

    public IReadOnlyList<SessionBM> Sessions { get; set; }

    public  SubjectBM Subject { get; set; }

    public IReadOnlyList<TaskReportBM> TaskReports { get; set; }
}