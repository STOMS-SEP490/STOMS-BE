
namespace STOMS.Service.BussinessModel;

public class UserDeviceBM
{
    public long UserDeviceId { get; set; }

    public long UserId { get; set; }

    public Guid DeviceUid { get; set; }

    public string Platform { get; set; }

    public string DeviceName { get; set; }

    public DateTime? LastSeenAt { get; set; }

    public string FcmToken { get; set; }

    public bool IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public  IReadOnlyList<AuthSessionBM> AuthSessions { get; set; }

    public UserBM User { get; set; }
}