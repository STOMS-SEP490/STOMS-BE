namespace STOMS.Service.BussinessModel;

public class AuthTokensBM
{
    public string AccessToken { get; set; }

    public DateTime AccessTokenExpiresAt { get; set; }

    public string RefreshToken { get; set; }

    public DateTime RefreshTokenExpiresAt { get; set; }
}

public class AuthLoginResultBM : AuthTokensBM
{
    /// <summary>UID thiết bị (FE gửi lên hoặc BE tạo mới). FE cần lưu lại để gửi khi refresh/logout.</summary>
    public Guid DeviceUid { get; set; }

    public long UserId { get; set; }

    public long? MemberId { get; set; }

    public string Email { get; set; }

    /// <summary>Role của user (phân quyền đăng nhập / JWT).</summary>
    public long UserRoleId { get; set; }

    /// <summary>Role nghiệp vụ của member (Teacher/TA/TeamLeader...).</summary>
    public long? MemberRoleId { get; set; }

    /// <summary>Team của member (nếu có gán team).</summary>
    public long? TeamId { get; set; }
}

