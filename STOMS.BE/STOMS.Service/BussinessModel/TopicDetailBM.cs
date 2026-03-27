namespace STOMS.Service.BussinessModel;

public class TopicDetailBM
{
    public long TopicId { get; set; }
    public string TopicName { get; set; }
    public string Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    public IReadOnlyList<TopicEventGroupItemBM> Events { get; set; } = Array.Empty<TopicEventGroupItemBM>();
    public IReadOnlyList<TopicSubjectItemBM> Subjects { get; set; } = Array.Empty<TopicSubjectItemBM>();
    public IReadOnlyList<TopicTeamItemBM> Teams { get; set; } = Array.Empty<TopicTeamItemBM>();
}

public class TopicEventGroupItemBM
{
    public long? EventId { get; set; }
    public string? EventCode { get; set; }
    public string? EventName { get; set; }
    public bool IsActive { get; set; }
    public IReadOnlyList<TopicEventSessionItemBM> EventSessions { get; set; } = Array.Empty<TopicEventSessionItemBM>();
}

public class TopicEventSessionItemBM
{
    public int? EventSessionNo { get; set; }
    public string? Title { get; set; }
}

public class TopicSubjectItemBM
{
    public long SubjectId { get; set; }
    public string? SubjectCode { get; set; }
    public string? SubjectName { get; set; }
    public bool IsActive { get; set; }
}

public class TopicTeamItemBM
{
    public long TeamId { get; set; }
    public string? TeamName { get; set; }
    public bool TeamTopicIsActive { get; set; }
    public DateTime? TeamTopicCreatedAt { get; set; }
    public TopicLeaderMemberItemBM? LeaderMember { get; set; }
}

public class TopicLeaderMemberItemBM
{
    public long MemberId { get; set; }
    public string? FullName { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Email { get; set; }
}

