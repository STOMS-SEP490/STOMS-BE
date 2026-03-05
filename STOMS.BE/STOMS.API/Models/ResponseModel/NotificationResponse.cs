

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class NotificationResponse
{
    public long NotificationId { get; set; }

    public long UserId { get; set; }

    public string Type { get; set; }

    public string Title { get; set; }

    public string Message { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? ReadAt { get; set; }

    public UserResponse User { get; set; }

}