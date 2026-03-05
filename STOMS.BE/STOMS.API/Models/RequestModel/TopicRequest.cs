
namespace STOMS.API.Models.RequestModel;

public class TopicFilterRequest
{
    public long? TopicId { get; set; }

    public string? TopicName { get; set; }

    public string? Description { get; set; }

    public DateTime? CreatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class TopicCreateRequest
{

    public string TopicName { get; set; }

    public string Description { get; set; }

}

public class TopicUpdateRequest
{
    public string TopicName { get; set; }

    public string Description { get; set; }
}