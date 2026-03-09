
namespace STOMS.Service.BussinessModel;

public class TopicBM
{
    public long TopicId { get; set; }

    public string TopicName { get; set; }

    public string Description { get; set; }

    public bool? IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public IReadOnlyList<EventSessionTopicBM> EventSessionTopics { get; set; }

    public IReadOnlyList<SubjectBM> Subjects { get; set; }

    public IReadOnlyList<TeamTopicBM> TeamTopics { get; set; }
}