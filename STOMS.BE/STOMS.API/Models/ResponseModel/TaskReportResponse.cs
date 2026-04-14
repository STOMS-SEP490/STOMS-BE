
namespace STOMS.API.Models.ResponseModel;

/// <summary>Thông tin member cơ bản (ví dụ người duyệt chi phí).</summary>
public class TaskReportMemberBasicResponse
{
    public long MemberId { get; set; }

    public long UserId { get; set; }

    public string AvatarUrl { get; set; }

    public string FullName { get; set; }
}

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

    /// <summary>approved_by_member_id — tổng hợp từ expense gần nhất có người duyệt (theo approved_at).</summary>
    public long? ApprovedByMemberId { get; set; }
    public string SessionTitle { get; set; }

    public string RequestName { get; set; }

    public TaskReportMemberBasicResponse ApprovedByMember { get; set; }

    public SessionResponse Session { get; set; }

    public RequestResponse Request { get; set; }

    public MemberResponse Member { get; set; }

    public IReadOnlyList<ExpenseResponse> Expenses { get; set; }
}