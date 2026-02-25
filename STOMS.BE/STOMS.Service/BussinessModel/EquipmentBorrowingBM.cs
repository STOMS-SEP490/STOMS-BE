

using STOMS.Service.Common;

namespace STOMS.Service.BussinessModel;

public  class EquipmentBorrowingBM
{
    public long EquipmentBorrowingId { get; set; }

    public long BorrowingId { get; set; }

    public long EquipmentId { get; set; }

    public EquipmentBorrowingStatus Status { get; set; }

    public DateTime? CheckoutAt { get; set; }

    public DateTime? CheckinAt { get; set; }

    public long? ReceivedByMemberId { get; set; }

    public  BorrowingBM Borrowing { get; set; }

    public  EquipmentBM Equipment { get; set; }

    public  MemberBM ReceivedByMember { get; set; }
}

public class EquipmentBorrowingUpdateBM
{
    public long ReceivedByMemberId { get; set; }
    public List<EquipmentBorrowingUpdateItemBM> Items { get; set; }
}
public class EquipmentBorrowingUpdateItemBM
{
    public long EquipmentBorrowingId { get; set; }
    public EquipmentBorrowingStatus Status { get; set; }  
}