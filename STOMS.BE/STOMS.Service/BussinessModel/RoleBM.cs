

namespace STOMS.Service.BussinessModel;

public class RoleBM
{
    public long RoleId { get; set; }

    public string RoleName { get; set; }

    public IReadOnlyList <UserBM> Users { get; set; }
}