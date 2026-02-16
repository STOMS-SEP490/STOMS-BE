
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