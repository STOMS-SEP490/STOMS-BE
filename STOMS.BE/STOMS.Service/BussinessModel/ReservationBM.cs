
namespace STOMS.Service.BussinessModel;

public class ReservationBM
{
    public long ReservationId { get; set; }

    public bool? IsTemporarilyCancelled { get; set; }

    public long? CreatedByMemberId { get; set; }

    public List<long> SessionIds { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public string? StartAtInput { get; set; }

    public string? EndAtInput { get; set; }

    public DateTime? CreatedAt { get; set; }

    public MemberBM CreatedByMember { get; set; }
    public int? TotalEquipments { get; set; }

    // Filter field: list các trạng thái cần filter ["null", "true", "false"]
    public List<string> IsTemporarilyCancelledStatuses { get; set; }

    public IReadOnlyList<EquipmentReservationBM> EquipmentReservations { get; set; }    

    public IReadOnlyList<SessionBM> Sessions { get; set; }
}

public class CheckAvailabilityBM
{
    public List<long>? CategoryIds { get; set; }   // đổi sang list

    public string? EquipmentName { get; set; }

    public string? EquipmentCode { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }
    public List<string>? Statuses { get; set; }
}