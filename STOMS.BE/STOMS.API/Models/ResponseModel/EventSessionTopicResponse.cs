namespace STOMS.API.Models.ResponseModel;

public class EventSessionTopicResponse
{
    public long EventSessionId { get; set; }

    public long TopicId { get; set; }

    /// <summary>
    /// Tên chủ đề (lấy từ Topic khi GetById includeDetails).
    /// </summary>
    public string TopicName { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public EventSessionResponse EventSession { get; set; }

    public TopicResponse Topic { get; set; }
}