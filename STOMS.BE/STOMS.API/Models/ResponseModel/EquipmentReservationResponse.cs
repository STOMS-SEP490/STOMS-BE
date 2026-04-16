

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class EquipmentReservationResponse
{
    public long ReservationId { get; set; }

    public long EquipmentId { get; set; }

    public bool? IsTemporarilyCancelled { get; set; }

    public DateTime? CreatedAt { get; set; }

    public EquipmentResponse Equipment { get; set; }

    public ReservationResponse Reservation { get; set; }
}