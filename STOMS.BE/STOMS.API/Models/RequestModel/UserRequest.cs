
namespace STOMS.API.Models.RequestModel;

public class UserFilterRequest
{
    public long? UserId { get; set; }

    public string? Email { get; set; }

    public string? PasswordHash { get; set; }

    public bool? IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? LockedAt { get; set; }

    public long? RoleId { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class UserCreateRequest
{

    public string Email { get; set; }

    public string PasswordHash { get; set; }

    public bool IsActive { get; set; }

    public long RoleId { get; set; }

}
public class UserUpdateRequest
{

    public string Email { get; set; }

    public string PasswordHash { get; set; }

    public bool IsActive { get; set; }

    public DateTime? LockedAt { get; set; }

    public long RoleId { get; set; }

}

/// <summary>Tạo 1 hoặc hàng loạt user. Số email phải bằng Số lượng. Mật khẩu mặc định stoms123 (đã hash).</summary>
public class UserBulkCreateRequest
{
    /// <summary>Số lượng user cần tạo (phải bằng số phần tử trong Emails).</summary>
    public int Quantity { get; set; }

    public long RoleId { get; set; }

    /// <summary>Danh sách email, số phần tử phải bằng Quantity.</summary>
    public List<string> Emails { get; set; } = new();
}

/// <summary>Gán 1 role cho 1 hoặc nhiều user.</summary>
public class UserAssignRoleRequest
{
    public long RoleId { get; set; }
    /// <summary>Danh sách UserId cần gán role.</summary>
    public List<long> UserIds { get; set; } = new();
}