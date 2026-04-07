using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace STOMS.API.Models.RequestModel;

public class EquipmentFilterRequest
{
    public long? CategoryId { get; set; }

    public string? SponsoredBy { get; set; }

    public string? EquipmentName { get; set; }

    public string? EquipmentCode { get; set; }
    public string? Status { get; set; }

    public string? Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class EquipmentCreateRequest
{

    [Required(ErrorMessage = "CategoryId là bắt buộc")]
    [Range(1, long.MaxValue, ErrorMessage = "CategoryId phải > 0")]
    public long CategoryId { get; set; }
    [Required(ErrorMessage = "SponsoredBy là bắt buộc")]
    [StringLength(255, ErrorMessage = "SponsoredBy tối đa 255 ký tự")]
    public string SponsoredBy { get; set; }

    [Required(ErrorMessage = "EquipmentName là bắt buộc")]
    [StringLength(255, ErrorMessage = "EquipmentName tối đa 255 ký tự")]
    public string EquipmentName { get; set; }

    [Required(ErrorMessage = "EquipmentCode là bắt buộc")]
    [StringLength(255, ErrorMessage = "EquipmentCode tối đa 255 ký tự")]
    public string EquipmentCode { get; set; }

    [StringLength(1000, ErrorMessage = "Description tối đa 1000 ký tự")]
    public string? Description { get; set; }

    public IFormFile? Img { get; set; }
    [Required(ErrorMessage = "HandoverMinuteImg là bắt buộc")]
    public IFormFile? HandoverMinuteImg { get; set; }


}
public class EquipmentInfoUpdateRequest
{
    [Required(ErrorMessage = "CategoryId là bắt buộc")]
    [Range(1, long.MaxValue, ErrorMessage = "CategoryId phải lớn hơn 0")]
    public long CategoryId { get; set; }

    [Required(ErrorMessage = "SponsoredBy là bắt buộc")]
    [MaxLength(255, ErrorMessage = "SponsoredBy tối đa 255 ký tự")]
    public string SponsoredBy { get; set; }

    [Required(ErrorMessage = "EquipmentName là bắt buộc")]
    [MaxLength(255, ErrorMessage = "EquipmentName tối đa 255 ký tự")]
    public string EquipmentName { get; set; }

    [Required(ErrorMessage = "EquipmentCode là bắt buộc")]
    [MaxLength(255, ErrorMessage = "EquipmentCode tối đa 255 ký tự")]
    public string EquipmentCode { get; set; }

    [StringLength(1000, ErrorMessage = "Description tối đa 1000 ký tự")]
    public string Description { get; set; }

    public IFormFile? Img { get; set; }
    public IFormFile? HandoverMinuteImg { get; set; }


}

public class EquipmentStatusUpdateRequest
{
    [Required(ErrorMessage = "Status là bắt buộc")]
    [MaxLength(50, ErrorMessage = "Status tối đa 50 ký tự")]
    public string Status { get; set; }
}