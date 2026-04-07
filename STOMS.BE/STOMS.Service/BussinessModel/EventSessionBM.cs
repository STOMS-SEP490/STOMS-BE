
namespace STOMS.Service.BussinessModel;

public class EventSessionBM
{
    public long EventSessionId { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    public long? EventId { get; set; }

    public TimeSpan? Duration { get; set; }

    public int? SessionNo { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public EventBM Event { get; set; }

    public IReadOnlyList<EventSessionSkillBM> EventSessionSkills { get; set; }

    public IReadOnlyList<EventSessionTopicBM> EventSessionTopics { get; set; }

    public IReadOnlyList<SessionBM> Sessions { get; set; }
}