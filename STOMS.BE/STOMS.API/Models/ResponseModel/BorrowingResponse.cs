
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
    public int? TotalEquipments { get; set; }

    public MemberBorrowingResponse BorrowedByMember { get; set; }

    public MemberBorrowingResponse LentByMember { get; set; }

    public IReadOnlyList<BorrowingEquipmentItemResponse> BorrowingEquipmentDetail { get; set; }

    public List<SessionResponse> Session { get; set; }

}

public class MemberBorrowingResponse
{
    public long MemberId { get; set; }

    public long UserId { get; set; }
    public string Email { get; set; }

    public string AvatarUrl { get; set; }

    public string FullName { get; set; }

    public string Phone { get; set; }

    public TeamBorrowingResponse Team { get; set; }

}
public class TeamBorrowingResponse
{
    public long TeamId { get; set; }

    public string TeamName { get; set; }

}
public class BorrowingEquipmentItemResponse
{
    public long EquipmentBorrowingId { get; set; }

    public long BorrowingId { get; set; }

    public long EquipmentId { get; set; }

    public string Status { get; set; }

    public DateTime? CheckoutAt { get; set; }

    public DateTime? CheckinAt { get; set; }

    public long? ReceivedByMemberId { get; set; }

    public EquipmentBorrowingDetailResponse Equipment { get; set; }

    public MemberBorrowingResponse ReceivedByMember { get; set; }
}

public class EquipmentBorrowingDetailResponse
{
    public long EquipmentId { get; set; }
    public string EquipmentName { get; set; }

    public string EquipmentCode { get; set; }
    public long CategoryId { get; set; }
    public string CategoryName { get; set; }

    public string Status { get; set; }
    public string? ImgLink { get; set; }
}