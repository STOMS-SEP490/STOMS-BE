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

    /// <summary>Role đang active trong token.</summary>
    public long ActiveRoleId { get; set; }

    /// <summary>Team của member (nếu có gán team).</summary>
    public long? TeamId { get; set; }
}

/// <summary>
/// Trả về khi user có 2 role khác nhau (UserRoleId != MemberRoleId).
/// FE hiển thị màn chọn role, sau đó gọi POST /api/auth/select-role.
/// </summary>
public class AuthRoleSelectionRequiredBM
{
    /// <summary>Short-lived token (5 phút) để xác thực bước chọn role, tránh nhập lại password.</summary>
    public string LoginSessionToken { get; set; }

    public DateTime LoginSessionTokenExpiresAt { get; set; }

    public long UserId { get; set; }

    public string Email { get; set; }

    public List<AvailableRoleBM> AvailableRoles { get; set; }
}

public class AvailableRoleBM
{
    public long RoleId { get; set; }
    public string RoleName { get; set; }
}

/// <summary>Kết quả sau khi chọn role hoặc switch role — chỉ trả access token mới.</summary>
public class AuthSwitchRoleResultBM
{
    public string AccessToken { get; set; }
    public DateTime AccessTokenExpiresAt { get; set; }
    public long ActiveRoleId { get; set; }
}

