
namespace STOMS.Service.BussinessModel;

public class EventBM
{
    public long EventId { get; set; }

    public string EventCode { get; set; }

    public string EventName { get; set; }

    public bool IsActive { get; set; }

    /// <summary>Phân trang/lọc: null = không lọc theo IsActive; true/false = lọc đúng giá trị.</summary>
    public bool? IsActiveFilter { get; set; }

    public string Description { get; set; }

    public TimeSpan Duration { get; set; }

    public int NumberOfSession { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public IReadOnlyList<EventSessionBM> EventSessions { get; set; }

    public IReadOnlyList<RequestBM> Requests { get; set; }
}