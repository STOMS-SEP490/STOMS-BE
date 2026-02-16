
namespace STOMS.API.Models.RequestModel;

public class EventFilterRequest
{
    public long? EventId { get; set; }

    public string? EventName { get; set; }

    public string? Status { get; set; }

    public string? Description { get; set; }

    public TimeSpan? Duration { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class EventCreateRequest
{

    public string EventName { get; set; }

    public string Status { get; set; }

    public string Description { get; set; }

    public TimeSpan? Duration { get; set; }

}

public class EventUpdateRequest
{


    public string Status { get; set; }

}