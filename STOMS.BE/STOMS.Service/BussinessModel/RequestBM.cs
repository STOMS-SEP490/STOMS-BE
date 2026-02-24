
namespace STOMS.Service.BussinessModel;

public  class RequestBM
{
    public long RequestId { get; set; }

    public long? SalesUserId { get; set; }

    public long? SubjectId { get; set; }

    public long? CourseId { get; set; }

    public long? EventId { get; set; }

    public DateOnly StartDate { get; set; }

    public int SessionsRequired { get; set; }

    public string RequestCode { get; set; }

    public string RequestName { get; set; }

    public string CustomerName { get; set; }

    public string Note { get; set; }

    public string Reason { get; set; }

    public string Status { get; set; }

    /// <summary>Filter nhiều status - ưu tiên hơn Status nếu có.</summary>
    public List<string>? Statuses { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByUserId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public  UserBM ApprovedByUser { get; set; }

    public IReadOnlyList<AttachmentBM> Attachments { get; set; }

    public  CourseBM Course { get; set; }

    public  EventBM Event { get; set; }

    public  UserBM SalesUser { get; set; }

    public IReadOnlyList<SessionBM> Sessions { get; set; }

    public  SubjectBM Subject { get; set; }

    public IReadOnlyList<TaskReportBM> TaskReports { get; set; }
}