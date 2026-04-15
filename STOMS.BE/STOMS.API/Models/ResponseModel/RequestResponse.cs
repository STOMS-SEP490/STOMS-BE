namespace STOMS.API.Models.ResponseModel;

public class RequestResponse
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

    public string Status { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByMemberId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public IReadOnlyList<AttachmentResponse> Attachments { get; set; }

    public IReadOnlyList<SessionResponse> Sessions { get; set; }

    public IReadOnlyList<TaskReportResponse> TaskReports { get; set; }

    /// <summary>Khi CourseId có giá trị: thông tin khóa học (chỉ bảng Course).</summary>
    public RequestCourseInfoResponse? Course { get; set; }

    /// <summary>Khi SubjectId có giá trị: thông tin môn học (chỉ bảng Subject).</summary>
    public RequestSubjectInfoResponse? Subject { get; set; }

    /// <summary>Khi EventId có giá trị: thông tin sự kiện (chỉ bảng Event).</summary>
    public RequestEventInfoResponse? Event { get; set; }

    /// <summary>Khi ProgramCoordinatorId có giá trị: thông tin cơ bản của Member (PC).</summary>
    public RequestProgramCoordinatorResponse? ProgramCoordinator { get; set; }

}