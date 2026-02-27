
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

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;
}

public class ReservationCreateRequest
{
    public long CreatedByMemberId { get; set; }

    public long? SessionId { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public List<EquipmentReservationItemCreateRequest> Equipment { get; set; }


}

public partial class EquipmentReservationItemCreateRequest
{
    public long EquipmentId { get; set; }
}




public class ReservationUpdateRequest
{

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public List<EquipmentReservationItemCreateRequest> Equipment { get; set; }

}