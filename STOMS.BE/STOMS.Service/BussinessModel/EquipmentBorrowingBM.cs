

namespace STOMS.Service.BussinessModel;

public  class EquipmentBorrowingBM
{
    public long EquipmentBorrowingId { get; set; }

    public long BorrowingId { get; set; }

    public long EquipmentId { get; set; }

    public string Status { get; set; }

    public DateTime? CheckoutAt { get; set; }

    public DateTime? CheckinAt { get; set; }

    public long? ReceivedByMemberId { get; set; }

    public  BorrowingBM Borrowing { get; set; }

    public  EquipmentBM Equipment { get; set; }

    public  MemberBM ReceivedByMember { get; set; }
}