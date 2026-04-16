

using STOMS.Service.Common;

namespace STOMS.Service.BussinessModel;

public class EquipmentBM
{
    public long EquipmentId { get; set; }

    public long CategoryId { get; set; }

    public string SponsoredBy { get; set; }

    public string EquipmentName { get; set; }
    public string CategoryName { get; set; }

    public string EquipmentCode { get; set; }

    public string HandoverMinute { get; set; }

    public EquipmentStatus Status { get; set; }

    public string Description { get; set; }
    public string ImgLink { get; set; }

    public DateTime? CreatedAt { get; set; }

    public CategoryBM Category { get; set; }

    public IReadOnlyList<EquipmentBorrowingBM> EquipmentBorrowings { get; set; }  // Đang mượn (status = Borrowed)

    public IReadOnlyList<EquipmentBorrowingBM> AllEquipmentBorrowings { get; set; } // Toàn bộ lịch sử

    public IReadOnlyList<EquipmentReservationBM> EquipmentReservations { get; set; }
    public ICollection<ReservationBM> UpcomingReservations { get; set; }
}