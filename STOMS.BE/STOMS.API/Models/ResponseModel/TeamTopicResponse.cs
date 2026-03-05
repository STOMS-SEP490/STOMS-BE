namespace STOMS.API.Models.ResponseModel;

public class TeamTopicResponse
{
    public long TeamId { get; set; }

    public long TopicId { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  TeamResponse Team { get; set; }

    public  TopicResponse Topic { get; set; }
}