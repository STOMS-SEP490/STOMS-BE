

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class EventSessionTopicResponse
{
    public long EventSessionId { get; set; }

    public long TopicId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public EventSessionResponse EventSession { get; set; }

    public TopicResponse Topic { get; set; }
}