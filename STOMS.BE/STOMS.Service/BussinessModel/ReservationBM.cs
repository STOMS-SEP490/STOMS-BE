
namespace STOMS.Service.BussinessModel;

public class ReservationBM
{
    public long ReservationId { get; set; }

    public bool? IsTemporarilyCancelled { get; set; }

    public long? CreatedByMemberId { get; set; }

    public long? SessionId { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public DateTime? CreatedAt { get; set; }

    public MemberBM CreatedByMember { get; set; }

    public IReadOnlyList<EquipmentReservationBM> EquipmentReservations { get; set; }

    public IReadOnlyList<SessionBM> Sessions { get; set; }
}

public class CheckAvailabilityBM
{
    public long? CategoryId { get; set; }

    public string? EquipmentName { get; set; }

    public string? EquipmentCode { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }
}