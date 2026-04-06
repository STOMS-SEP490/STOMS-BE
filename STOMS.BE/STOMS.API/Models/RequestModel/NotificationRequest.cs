

namespace STOMS.API.Models.RequestModel;

public class NotificationFilterRequest
{
    public long? NotificationId { get; set; }

    public string? Type { get; set; }

    public string? Title { get; set; }

    public string? Message { get; set; }

    /// <summary>true = đã đọc (ReadAt != null), false = chưa đọc (ReadAt == null), null = không lọc</summary>
    public bool? IsRead { get; set; }

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class NotificationCreateRequest
{

    public long UserId { get; set; }

    public string Type { get; set; }

    public string Title { get; set; }

    public string Message { get; set; }

}

/// <summary>Body cho POST api/notifications (test push FCM)</summary>
public class NotificationPushRequest
{
    public IReadOnlyList<long> MemberIds { get; set; }

    public string Type { get; set; }

    public string Title { get; set; }

    public string Message { get; set; }
}

public class SessionCannotBeAssignedNotifyRequest
{
    public long SessionId { get; set; }
    public string Reason { get; set; }
}

public class NotificationUpdateRequest
{
    public DateTime? ReadAt { get; set; }
}