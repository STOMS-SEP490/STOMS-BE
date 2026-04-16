

namespace STOMS.API.Models.RequestModel;

public class EquipmentReservationFilterRequest
{
    public long? ReservationId { get; set; }

    public long? EquipmentId { get; set; }

    public bool? IsTemporarilyCancelled { get; set; }

    public DateTime? CreatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}


public class EquipmentReservationCreateRequest
{
    public long ReservationId { get; set; }

    public long EquipmentId { get; set; }

}