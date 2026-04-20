namespace STOMS.Repository.Models;

/// <summary>
/// Tham số filter nâng cao cho Session, không phụ thuộc vào Service layer.
/// Dùng trong ISessionRepository.GetPagedFilteredWithExtrasAsync.
/// </summary>
public class SessionExtrasFilter
{
    public long? SessionId { get; set; }
    public long? RequestId { get; set; }
    public int? SessionNo { get; set; }

    /// <summary>
    /// Lọc theo nhiều status (SMALLINT). Rỗng = không lọc.
    /// </summary>
    public IReadOnlyList<short>? Statuses { get; set; }

    public long? SubjectSessionId { get; set; }
    public long? EventSessionId { get; set; }
    public long? BorrowingId { get; set; }
    public long? ReservationId { get; set; }
    public string? Location { get; set; }
    public bool? IsOnline { get; set; }

    /// <summary>Lọc sessions thuộc team này (qua TeamSessions).</summary>
    public long? TeamId { get; set; }

    /// <summary>Lọc sessions có assignment của member này (qua Assignments).</summary>
    public long? MemberId { get; set; }

    /// <summary>Lọc sessions theo request.ProgramCoordinatorId.</summary>
    public long? ProgramCoordinatorId { get; set; }

    /// <summary>true: có contract, false: chưa có contract (theo ContractMemberId).</summary>
    public bool? HasContract { get; set; }

    /// <summary>MemberId dùng để check contract exists/not exists.</summary>
    public long? ContractMemberId { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }
}
