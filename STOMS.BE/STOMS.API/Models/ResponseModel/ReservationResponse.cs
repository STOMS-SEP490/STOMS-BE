
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class ReservationResponse
{
    public long ReservationId { get; set; }

    public long? CreatedByUserId { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public DateTime? CreatedAt { get; set; }


    public IReadOnlyList<EquipmentReservationResponse> EquipmentReservations { get; set; }
    public IReadOnlyList<SessionResponse> Sessions { get; set; }

}