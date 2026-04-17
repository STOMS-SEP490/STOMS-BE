
using STOMS.Service.Common;

namespace STOMS.Service.BussinessModel;

public  class BorrowingBM
{
    public long BorrowingId { get; set; }

    public BorrowingStatus Status { get; set; }

    // ==== Filter inputs (raw strings) ====
    public string? StatusFilter { get; set; }
    public string? ReturnedDueDateFilter { get; set; }
    public string? CreatedAtFilter { get; set; }
    public long? EquipmentIdFilter { get; set; }

    public List<long> SessionIds { get; set; }

    public string Description { get; set; }

    public string Note { get; set; }

    public long BorrowedByMemberId { get; set; }

    public long LentByMemberId { get; set; }

    public DateTime? ReturnedDueDate { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  MemberBM BorrowedByMember { get; set; }

    public IReadOnlyList<EquipmentBorrowingBM> EquipmentBorrowings { get; set; }
    public  MemberBM LentByMember { get; set; }

    public IReadOnlyList<SessionBM> Sessions { get; set; }
}