namespace STOMS.API.Models.ResponseModel;

public class TeamTopicResponse
{
    public long TeamId { get; set; }

    public long TopicId { get; set; }

    /// <summary>
    /// Tên chủ đề (lấy từ Topic khi include details).
    /// </summary>
    public string TopicName { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  TeamResponse Team { get; set; }

    public  TopicResponse Topic { get; set; }
}