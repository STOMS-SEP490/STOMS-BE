

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class EquipmentResponse
{
    public long EquipmentId { get; set; }

    public long CategoryId { get; set; }

    public string SponsoredBy { get; set; }

    public string EquipmentName { get; set; }

    public string EquipmentCode { get; set; }

    public string HandoverMinute { get; set; }

    public string Status { get; set; }

    public string Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    public IReadOnlyList<EquipmentBorrowingResponse> EquipmentBorrowings { get; set; }

    public IReadOnlyList<EquipmentReservationResponse> EquipmentReservations { get; set; }

}