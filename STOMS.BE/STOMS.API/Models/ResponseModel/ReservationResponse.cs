
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class ReservationResponse
{
    public long ReservationId { get; set; }

    public long? CreatedByMemberId { get; set; }
    public bool? IsTemporarilyCancelled { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public DateTime? CreatedAt { get; set; }
    public int? TotalEquipments { get; set; }

    public CreateByUserReservationResponse CreatedByUser { get; set; }

    public IReadOnlyList<EquipmentReservationItemResponse> EquipmentReservations { get; set; }
    public IReadOnlyList<SessionReservationResponse> Sessions { get; set; }

}
public class CreateByUserReservationResponse
{
    public long MemberId { get; set; }

    public long UserId { get; set; }

    public string AvatarUrl { get; set; }

    public string Email { get; set; }

    public string FullName { get; set; }

    public string Phone { get; set; }

}
public class EquipmentReservationItemResponse
{
    public long EquipmentId { get; set; }

    public bool? IsTemporarilyCancelled { get; set; }

    public DateTime? CreatedAt { get; set; }

    public EquipmentItemResponse Equipment { get; set; }

}
public class EquipmentItemResponse
{
    public long EquipmentId { get; set; }

    public long CategoryId { get; set; }
    public string CategoryName { get; set; }

    public string EquipmentName { get; set; }

    public string EquipmentCode { get; set; }

    public string Status { get; set; }
    public string? ImgLink { get; set; }

}

public class SessionReservationResponse
{
    public long SessionId { get; set; }

    public int SessionNo { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public string Notes { get; set; }

    public string Status { get; set; }

    public string Location { get; set; }

    public bool? IsOnline { get; set; }


}