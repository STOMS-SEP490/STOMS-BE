

namespace STOMS.API.Models.RequestModel;

public class EquipmentFilterRequest
{
    public long? EquipmentId { get; set; }

    public long? CategoryId { get; set; }

    public string? SponsoredBy { get; set; }

    public string? EquipmentName { get; set; }

    public string? EquipmentCode { get; set; }

    public string? HandoverMinute { get; set; }

    public string? Status { get; set; }

    public string? Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class EquipmentCreateRequest
{

    public long CategoryId { get; set; }

    public string SponsoredBy { get; set; }

    public string EquipmentName { get; set; }

    public string EquipmentCode { get; set; }

    public string HandoverMinute { get; set; }

    public string Status { get; set; }

    public string Description { get; set; }

}
public class EquipmentUpdateRequest
{

    public long CategoryId { get; set; }

    public string SponsoredBy { get; set; }

    public string EquipmentName { get; set; }

    public string EquipmentCode { get; set; }

    public string HandoverMinute { get; set; }

    public string Status { get; set; }

    public string Description { get; set; }

}