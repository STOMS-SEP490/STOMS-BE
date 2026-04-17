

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
    //public IReadOnlyList<BorrowingResponse> HistoryBorrowings { get; set; }

    public IReadOnlyList<EquipmentBorrowingItemResponse> CurrentBorrowings { get; set; }

    public IReadOnlyList<EquipmentReservationInfoResponse> UpcomingReservations { get; set; }

}

public class EquipmentBorrowingItemResponse
{
    public long EquipmentBorrowingId { get; set; }

    public long BorrowingId { get; set; }

    public long EquipmentId { get; set; }

    public string Status { get; set; }

    public DateTime? CheckoutAt { get; set; }

    public DateTime? CheckinAt { get; set; }

    public long? ReceivedByMemberId { get; set; }

    public string? ReceivedByMemberName { get; set; }

    public DateTime? ReturnedDueDate { get; set; }

    public string? BorrowingDescription { get; set; }

    public string? BorrowingNote { get; set; }

    public long? BorrowedByMemberId { get; set; }

    public string? BorrowedByMemberName { get; set; }

    public long? LentByMemberId { get; set; }

    public string? LentByMemberName { get; set; }

    public IReadOnlyList<EquipmentRelatedSessionResponse> Sessions { get; set; }
}

public class EquipmentReservationInfoResponse
{
    public long ReservationId { get; set; }
    public DateTime? StartAt { get; set; }
    public DateTime? EndAt { get; set; }
    public DateTime? CreatedAt { get; set; }
    public long? CreatedByMemberId { get; set; }
    public string? CreatedByMemberName { get; set; }
    public IReadOnlyList<EquipmentRelatedSessionResponse> Sessions { get; set; }
}

public class EquipmentRelatedSessionResponse
{
    public long SessionId { get; set; }
    public int SessionNo { get; set; }
    public DateTime? StartAt { get; set; }
    public DateTime? EndAt { get; set; }
    public long? RequestId { get; set; }
    public string? RequestCode { get; set; }

}