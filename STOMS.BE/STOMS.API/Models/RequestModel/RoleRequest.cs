

namespace STOMS.API.Models.RequestModel;

public class RoleFilterRequest
{
    public long? RoleId { get; set; }

    public string? RoleName { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class RoleCreateRequest
{
    public string RoleName { get; set; }
}

public class RoleUpdateRequest
{
    public string RoleName { get; set; }
}