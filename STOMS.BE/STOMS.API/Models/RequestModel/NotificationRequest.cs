

namespace STOMS.API.Models.RequestModel;

public class NotificationFilterRequest
{
    public long? NotificationId { get; set; }

    public long? UserId { get; set; }

    public string? Type { get; set; }

    public string? Title { get; set; }

    public string? Message { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? ReadAt { get; set; }

    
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
public class NotificationUpdateRequest
{
    public DateTime? ReadAt { get; set; }
}