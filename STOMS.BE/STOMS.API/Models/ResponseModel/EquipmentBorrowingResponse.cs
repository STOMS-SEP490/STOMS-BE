

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class EquipmentBorrowingResponse
{
    public long EquipmentBorrowingId { get; set; }

    public long BorrowingId { get; set; }

    public long EquipmentId { get; set; }

    public string Status { get; set; }

    public DateTime? CheckoutAt { get; set; }

    public DateTime? CheckinAt { get; set; }

    public long? ReceivedByMemberId { get; set; }

    public BorrowingResponse Borrowing { get; set; }

    public EquipmentResponse Equipment { get; set; }

    public MemberResponse ReceivedByMember { get; set; }
}