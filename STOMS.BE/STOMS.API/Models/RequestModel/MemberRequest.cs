namespace STOMS.API.Models.RequestModel;

public class MemberFilterRequest
{
    public long? MemberId { get; set; }

    public long? UserId { get; set; }

    public string? Email { get; set; }

    public long? TeamId { get; set; }

    public long? RoleId { get; set; }

    public long? UserRoleId { get; set; }

    public string? AvatarUrl { get; set; }

    public string? FullName { get; set; }

    public string? Phone { get; set; }

    public string? Address { get; set; }

    public string? Cin { get; set; }

    public string? BankCode { get; set; }

    public string? BankName { get; set; }

    public string? TaxNumber { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}
public class MemberCreateRequest
{
    public string? Email { get; set; }

    public string? FullName { get; set; }

    public long RoleId { get; set; }

    public string? Phone { get; set; }

    public string? Address { get; set; }

    public string? Cin { get; set; }

    public string? BankCode { get; set; }

    public string? BankName { get; set; }

    public string? TaxNumber { get; set; }
}


public class MemberUpdateRequest
{
    public string? FullName { get; set; }

    public string? Phone { get; set; }

    public string? Address { get; set; }

    public string? Cin { get; set; }

    public string? BankCode { get; set; }

    public string? BankName { get; set; }

    public string? TaxNumber { get; set; }
}

public class MemberManagerUpdateRequest
{
    public string? FullName { get; set; }

    public string? Phone { get; set; }

    public string? Address { get; set; }

    public string? Cin { get; set; }

    public string? BankCode { get; set; }

    public string? BankName { get; set; }

    public string? TaxNumber { get; set; }
}

public class MemberAssignRoleRequest
{
    public long RoleId { get; set; }
}