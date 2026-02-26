
namespace STOMS.API.Models.RequestModel;

public class EventSessionItemRequest
{
    public string Title { get; set; }

    public string Description { get; set; }

    public TimeSpan? Duration { get; set; }

    public int? SessionNo { get; set; }
}

public class EventFilterRequest
{
    public long? EventId { get; set; }

    public string? EventCode { get; set; }

    public string? EventName { get; set; }

    public bool? IsActive { get; set; }

    public string? Description { get; set; }

    public TimeSpan? Duration { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class EventCreateRequest
{

    public string EventCode { get; set; }

    public string EventName { get; set; }

    /// <summary>Không bắt buộc. BE sẽ mặc định tạo IsActive = true.</summary>
    public bool? IsActive { get; set; }

    public string Description { get; set; }

    public TimeSpan? Duration { get; set; }

    /// <summary>Danh sách eventSession cần tạo cùng event. Bắt buộc ít nhất 1 item.</summary>
    public List<EventSessionItemRequest> EventSessions { get; set; } = new();

}

public class EventUpdateRequest
{


    public bool IsActive { get; set; }

}