

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class EquipmentResponse
{
    public long EquipmentId { get; set; }

    public long CategoryId { get; set; }
    public string CategoryName { get; set; }

    public string SponsoredBy { get; set; }

    public string EquipmentName { get; set; }

    public string EquipmentCode { get; set; }

    public string HandoverMinute { get; set; }

    public string Status { get; set; }

    public string Description { get; set; }
    public string? ImgLink { get; set; }

    public DateTime? CreatedAt { get; set; }

    public IReadOnlyList<EquipmentBorrowingItemResponse> CurrentBorrowings { get; set; }

    public IReadOnlyList<EquipmentReservationInfoResponse> UpcomingReservations { get; set; }

}

public class EquipmentBorrowingItemResponse
{
    public long EquipmentBorrowingId { get; set; }

    public string Status { get; set; }

    public DateTime? CheckoutAt { get; set; }

    public DateTime? CheckinAt { get; set; }

    public long? ReceivedByMemberId { get; set; }

}

public class EquipmentReservationInfoResponse
{
    public long ReservationId { get; set; }
    public DateTime? StartAt { get; set; }
    public DateTime? EndAt { get; set; }
    public DateTime? CreatedAt { get; set; }
    public long? CreatedByMemberId { get; set; }

}