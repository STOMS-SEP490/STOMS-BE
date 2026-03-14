
namespace STOMS.API.Models.ResponseModel;

public class TaskReportResponse
{
    public long TaskReportId { get; set; }

    public long? MemberId { get; set; }

    public long RequestId { get; set; }

    public long? SessionId { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public DateTime? CreatedAt { get; set; }

    public SessionResponse Session { get; set; }

    public RequestResponse Request { get; set; }

    public MemberResponse Member { get; set; }

    public IReadOnlyList<ExpenseResponse> Expenses { get; set; }
}