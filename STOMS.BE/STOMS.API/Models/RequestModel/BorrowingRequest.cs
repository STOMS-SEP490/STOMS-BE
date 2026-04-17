
using System.ComponentModel.DataAnnotations;

namespace STOMS.API.Models.RequestModel;

public class BorrowingFilterRequest
{
    public string? Status { get; set; }

    public string? Description { get; set; }

    public string? Note { get; set; }

    public long? BorrowedByMemberId { get; set; }

    public long? LentByMemberId { get; set; }

    // Nhận raw string để tránh lỗi binding mặc định; parse + validate trong service
    public string? ReturnedDueDate { get; set; }

    // Nhận raw string để tránh lỗi binding mặc định; parse + validate trong service
    public string? CreatedAt { get; set; }

    public long? EquipmentId { get; set; }

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
public class BorrowingCreateRequest
{
    // Không dùng DataAnnotations: [ApiController] sẽ trả lỗi validation mặc định. Validate thủ công trong BorrowingService.CreateAsync.
    public string? Description { get; set; }

    public string? Note { get; set; }

    public List<long>? SessionIds { get; set; }

    public long? BorrowedByMemberId { get; set; }

    public DateTime? ReturnedDueDate { get; set; }

    public List<BorrowingEquipmentCreateItem>? EquipmentItems { get; set; }


}
public class BorrowingEquipmentCreateItem
{
    public long? EquipmentId { get; set; }

}

public class BorrowingInfoUpdateRequest
{
    public string? Description { get; set; }

    public string? Note { get; set; }

}
public class BorrowingStatusUpdateRequest
{
    public string? Status { get; set; }
}