
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class EventResponse
{
    public long EventId { get; set; }

    public string EventCode { get; set; }

    public string EventName { get; set; }

    public bool IsActive { get; set; }

    public string Description { get; set; }

    public TimeSpan? Duration { get; set; }

    public int NumberOfSession { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public IReadOnlyList<EventSessionResponse> EventSessions { get; set; } 

    public IReadOnlyList<RequestResponse> Requests { get; set; }

}