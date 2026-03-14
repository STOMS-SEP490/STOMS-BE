
using System.ComponentModel.DataAnnotations;

namespace STOMS.API.Models.RequestModel;

public class BorrowingFilterRequest
{
    public string? Status { get; set; }

    public string? Description { get; set; }

    public string? Note { get; set; }

    public long? BorrowedByMemberId { get; set; }

    public long? LentByMemberId { get; set; }

    public DateTime? ReturnedDueDate { get; set; }

    public DateTime? CreatedAt { get; set; }

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
public class BorrowingCreateRequest
{

    [MaxLength(1000, ErrorMessage = "Description tối đa 1000 ký tự")]
    public string Description { get; set; }

    [MaxLength(255, ErrorMessage = "Note tối đa 255 ký tự")]
    public string Note { get; set; }

    public List<long> SessionIds { get; set; }


    [Required(ErrorMessage = "BorrowedByMemberId là bắt buộc")]
    [Range(1, long.MaxValue, ErrorMessage = "BorrowedByMemberId không hợp lệ")]
    public long BorrowedByMemberId { get; set; }

    [Required(ErrorMessage = "LentByMemberId là bắt buộc")]
    [Range(1, long.MaxValue, ErrorMessage = "LentByMemberId không hợp lệ")]
    public long LentByMemberId { get; set; }

    [Required(ErrorMessage = "ReturnedDueDate là bắt buộc")]
    public DateTime ReturnedDueDate { get; set; }

    [Required(ErrorMessage = "Phải có ít nhất 1 thiết bị")]
    [MinLength(1, ErrorMessage = "Phải có ít nhất 1 thiết bị")]
    public List<BorrowingEquipmentCreateItem> EquipmentItems { get; set; }


}
public class BorrowingEquipmentCreateItem
{
    [Required(ErrorMessage = "EquipmentId là bắt buộc")]
    [Range(1, long.MaxValue, ErrorMessage = "EquipmentId không hợp lệ")]
    public long EquipmentId { get; set; }

}

public class BorrowingInfoUpdateRequest
{
    [MaxLength(1000, ErrorMessage = "Description tối đa 1000 ký tự")]
    public string Description { get; set; }

    [MaxLength(255, ErrorMessage = "Note tối đa 255 ký tự")]
    public string Note { get; set; }

}
public class BorrowingStatusUpdateRequest
{
    [Required(ErrorMessage = "Status là bắt buộc")]
    [MaxLength(50, ErrorMessage = "Status tối đa 50 ký tự")]
    public string Status { get; set; }
}