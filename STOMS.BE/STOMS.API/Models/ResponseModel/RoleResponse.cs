

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class RoleResponse
{
    public long RoleId { get; set; }

    public string RoleName { get; set; }

    public IReadOnlyList<UserResponse> Users { get; set; }


}