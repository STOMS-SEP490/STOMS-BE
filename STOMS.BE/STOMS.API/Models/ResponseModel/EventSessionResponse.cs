
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class EventSessionResponse
{
    public long EventSessionId { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    public long? EventId { get; set; }

    public TimeSpan? Duration { get; set; }

    public int? SessionNo { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public  EventResponse Event { get; set; }

    public IReadOnlyList<EventSessionSkillResponse> EventSessionSkills { get; set; } 

    public  IReadOnlyList<EventSessionTopicResponse> EventSessionTopics { get; set; } 

    public IReadOnlyList<SessionResponse> Sessions { get; set; }

}