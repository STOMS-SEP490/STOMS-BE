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
    // Không dùng DataAnnotations: [ApiController] sẽ trả lỗi validation mặc định. Validate thủ công trong EquipmentService.CreateAsync.
    public long? CategoryId { get; set; }

    public string? SponsoredBy { get; set; }

    public string? EquipmentName { get; set; }

    public string? EquipmentCode { get; set; }

    public string? Description { get; set; }

    public IFormFile? Img { get; set; }

    public IFormFile? HandoverMinuteImg { get; set; }
}
public class EquipmentInfoUpdateRequest
{
    // Không dùng DataAnnotations: [ApiController] sẽ trả lỗi validation mặc định. Validate thủ công trong EquipmentService.UpdateAsync.
    public long? CategoryId { get; set; }

    public string? SponsoredBy { get; set; }

    public string? EquipmentName { get; set; }

    public string? EquipmentCode { get; set; }

    public string? Description { get; set; }

    public IFormFile? Img { get; set; }
    public IFormFile? HandoverMinuteImg { get; set; }


}

public class EquipmentStatusUpdateRequest
{
   
    public string? Status { get; set; }
}