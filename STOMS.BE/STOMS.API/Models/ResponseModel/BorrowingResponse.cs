
namespace STOMS.API.Models.ResponseModel;

public class BorrowingResponse
{
    public long BorrowingId { get; set; }

    public string Status { get; set; }

    public string Description { get; set; }

    public string Note { get; set; }

    public long BorrowedByMemberId { get; set; }

    public long LentByMemberId { get; set; }

    public DateTime? ReturnedDueDate { get; set; }

    public DateTime? CreatedAt { get; set; }

    public MemberResponse BorrowedByMember { get; set; }

    public MemberResponse LentByMember { get; set; }


}