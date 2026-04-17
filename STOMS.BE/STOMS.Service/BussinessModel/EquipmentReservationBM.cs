

namespace STOMS.Service.BussinessModel;

public  class EquipmentReservationBM
{
    public long ReservationId { get; set; }

    public long EquipmentId { get; set; }
    public bool? IsTemporarilyCancelled { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  EquipmentBM Equipment { get; set; }

    public  ReservationBM Reservation { get; set; }
}