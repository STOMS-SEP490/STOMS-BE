
namespace STOMS.API.Models.RequestModel;

public class TeamTopicFilterRequest
{
    public long? TeamId { get; set; }

    public long? TopicId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class TeamTopicCreateRequest
{
    public long TeamId { get; set; }

    public long TopicId { get; set; }

}