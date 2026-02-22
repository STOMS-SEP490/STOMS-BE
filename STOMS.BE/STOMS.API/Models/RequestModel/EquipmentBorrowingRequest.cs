

namespace STOMS.API.Models.RequestModel;

public class EquipmentBorrowingFilterRequest
{
    public long? EquipmentBorrowingId { get; set; }

    public long? BorrowingId { get; set; }

    public long? EquipmentId { get; set; }

    public string? Status { get; set; }

    public DateTime? CheckoutAt { get; set; }

    public DateTime? CheckinAt { get; set; }

    public long? ReceivedByMemberId { get; set; }

    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}
public class EquipmentBorrowingCreateRequest
{

    public long BorrowingId { get; set; }

    public long EquipmentId { get; set; }


}
public class EquipmentBorrowingUpdateRequest
{
    public long ReceivedByMemberId { get; set; }
    public List<EquipmentBorrowingUpdateItem> Items { get; set; }
}
public class EquipmentBorrowingUpdateItem
{
    public long EquipmentBorrowingId { get; set; }
    public string Status { get; set; }   // RETURNED / DAMAGED / LOST
}
