using System.Collections.Generic;

namespace STOMS.API.Models.RequestModel;

public class EventSessionTopicFilterRequest
{
    public long? EventSessionId { get; set; }

    public long? TopicId { get; set; }

    public DateTime? CreatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class EventSessionTopicCreateRequest
{
    public long EventSessionId { get; set; }

    public long TopicId { get; set; }

}

public class EventSessionTopicBulkRequest
{
    public List<long> TopicIds { get; set; } = new();
}