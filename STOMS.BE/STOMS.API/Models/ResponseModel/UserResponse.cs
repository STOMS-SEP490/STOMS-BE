
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class UserResponse
{
    public long UserId { get; set; }

    public long MemberId { get; set; }
    public string Email { get; set; }
    public string AvatarUrl { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? LockedAt { get; set; }

    public long RoleId { get; set; }

    public MemberResponse Member { get; set; }
    public IReadOnlyList<NotificationResponse> Notifications { get; set; }
    public RoleResponse Role { get; set; }

    public IReadOnlyList<UserDeviceResponse> UserDevices { get; set; }

}