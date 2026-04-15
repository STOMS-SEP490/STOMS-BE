
using STOMS.Repository.Models;
using System.ComponentModel.DataAnnotations;

namespace STOMS.API.Models.RequestModel;

public class ReservationFilterRequest
{
    public long? ReservationId { get; set; }

    public bool? IsTemporarilyCancelled { get; set; }

    public long? CreatedByMemberId { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public DateTime? CreatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class CheckAvailabilityRequest
{
    public List<long>? CategoryIds { get; set; }   // đổi sang list
    [MaxLength(255)]

    public string? EquipmentName { get; set; }
    [MaxLength(100)]

    public string? EquipmentCode { get; set; }
    [Required]

    public DateTime? StartAt { get; set; }
    [Required]

    public DateTime? EndAt { get; set; }

    public List<string>? Statuses { get; set; }
    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;
}

public class ReservationBulkCreateRequest
{
    // Không dùng DataAnnotations: validate thủ công ở ReservationService.CreateAsync
    public List<ReservationCreateRequest>? Reservations { get; set; }
}

public class ReservationCreateRequest
{
    public List<long>? SessionIds { get; set; }

    public string? StartAt { get; set; }

    public string? EndAt { get; set; }

    public List<EquipmentReservationItemCreateRequest>? Equipment { get; set; }


}

public partial class EquipmentReservationItemCreateRequest
{
    public long? EquipmentId { get; set; }
}




public class ReservationUpdateRequest
{

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }
    public List<long> SessionIds { get; set; }


    public List<EquipmentReservationItemCreateRequest> Equipment { get; set; }

}

public class ReservationStatusRequest
{
    public long ReservationId { get; set; }

    public List<long> EquipmentId { get; set; } = new();
}