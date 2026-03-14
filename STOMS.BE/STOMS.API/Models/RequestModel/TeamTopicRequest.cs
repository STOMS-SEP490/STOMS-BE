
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

/// <summary>Gán nhiều chủ đề (topic) cho một nhóm (team).</summary>
public class TeamTopicBulkCreateRequest
{
    public long TeamId { get; set; }

    public List<long> TopicIds { get; set; } = new();
}

/// <summary>Gỡ một hoặc nhiều chủ đề khỏi nhóm (teamId lấy từ route).</summary>
public class TeamTopicBulkRemoveRequest
{
    public List<long> TopicIds { get; set; } = new();
}