
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class TopicResponse
{
    public long TopicId { get; set; }

    public string TopicName { get; set; }

    public string Description { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public IReadOnlyList<EventSessionTopicResponse> EventSessionTopics { get; set; } 

    public IReadOnlyList<SubjectResponse> Subjects { get; set; } 

    public IReadOnlyList<TeamTopicResponse> TeamTopics { get; set; } 

}