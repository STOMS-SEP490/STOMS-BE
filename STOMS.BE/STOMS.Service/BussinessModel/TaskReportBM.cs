
namespace STOMS.Service.BussinessModel;

public class TaskReportBM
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

    public RequestBM Request { get; set; }

    public SessionBM Session { get; set; }

    public MemberBM Member { get; set; }

    public IReadOnlyList<ExpenseBM> Expenses { get; set; }
}