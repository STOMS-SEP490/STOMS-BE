
namespace STOMS.API.Models.RequestModel;

public class UserFilterRequest
{
    public long? UserId { get; set; }

    public string? Email { get; set; }

    //public string? PasswordHash { get; set; }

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
/// <summary>PUT user chỉ cập nhật Email, RoleId, IsActive. Đổi mật khẩu dùng endpoint change-password.</summary>
public class UserUpdateRequest
{
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public long RoleId { get; set; }
}

/// <summary>Body cho PUT api/users/{id}/change-password</summary>
public class UserChangePasswordRequest
{
    public string? OldPassword { get; set; } = string.Empty;
    public string? NewPassword { get; set; } = string.Empty;
    public string? ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>Một phần tử khi tạo user bulk: email + thông tin member (tùy chọn). Nếu có bất kỳ thông tin member nào thì sẽ tạo member tương ứng.</summary>
public class UserBulkItemRequest
{
    public string Email { get; set; } = string.Empty;

    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public long? TeamId { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Cin { get; set; }
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
    public string? TaxNumber { get; set; }
}

/// <summary>Tạo hàng loạt user (mật khẩu mặc định stoms123 đã hash). Mỗi phần tử có thể kèm thông tin member để tạo member tương ứng.</summary>
public class UserBulkCreateRequest
{
    public long RoleId { get; set; }

    /// <summary>Danh sách user: mỗi phần tử gồm Email (bắt buộc) và các trường member tùy chọn.</summary>
    public List<UserBulkItemRequest> Users { get; set; } = new();
}

/// <summary>Gán 1 role cho 1 hoặc nhiều user.</summary>
public class UserAssignRoleRequest
{
    public long RoleId { get; set; }
    /// <summary>Danh sách UserId cần gán role.</summary>
    public List<long> UserIds { get; set; } = new();
}