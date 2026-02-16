
namespace STOMS.Service.BussinessModel;

public class ReservationBM
{
    public long ReservationId { get; set; }

    public long? CreatedByUserId { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public DateTime? CreatedAt { get; set; }

    public UserBM CreatedByUser { get; set; }

    public IReadOnlyList<EquipmentReservationBM> EquipmentReservations { get; set; }

    public IReadOnlyList<SessionBM> Sessions { get; set; }
}