namespace STOMS.API.Models.ResponseModel;

public class TopicDetailResponse
{
    public long TopicId { get; set; }
    public string TopicName { get; set; }
    public string Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    public IReadOnlyList<TopicEventGroupItemResponse> Events { get; set; } = Array.Empty<TopicEventGroupItemResponse>();
    public IReadOnlyList<TopicSubjectItemResponse> Subjects { get; set; } = Array.Empty<TopicSubjectItemResponse>();
    public IReadOnlyList<TopicTeamItemResponse> Teams { get; set; } = Array.Empty<TopicTeamItemResponse>();
}

public class TopicEventGroupItemResponse
{
    public long? EventId { get; set; }
    public string? EventCode { get; set; }
    public string? EventName { get; set; }
    public bool IsActive { get; set; }
    public IReadOnlyList<TopicEventSessionItemResponse> EventSessions { get; set; } = Array.Empty<TopicEventSessionItemResponse>();
}

public class TopicEventSessionItemResponse
{
    public int? EventSessionNo { get; set; }
    public string? Title { get; set; }
}

public class TopicSubjectItemResponse
{
    public long SubjectId { get; set; }
    public string? SubjectCode { get; set; }
    public string? SubjectName { get; set; }
    public bool IsActive { get; set; }
}

public class TopicTeamItemResponse
{
    public long TeamId { get; set; }
    public string? TeamName { get; set; }
    public bool TeamTopicIsActive { get; set; }
    public DateTime? TeamTopicCreatedAt { get; set; }
    public TopicLeaderMemberItemResponse? LeaderMember { get; set; }
}

public class TopicLeaderMemberItemResponse
{
    public long MemberId { get; set; }
    public string? FullName { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Email { get; set; }
}

