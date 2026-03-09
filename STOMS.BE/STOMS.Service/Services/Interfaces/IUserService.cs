using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Services.Interfaces
{
    public interface IUserService : ICrudService<UserBM>
    {
        Task<IReadOnlyList<UserBM>> CreateBulkAsync(long roleId, IReadOnlyList<UserBulkItemBM> items);
        Task<UserBM?> SetActiveAsync(long userId, bool isActive);
        Task<IReadOnlyList<UserBM>> AssignRoleAsync(long roleId, IReadOnlyList<long> userIds);
        Task<UserBM?> ChangePasswordAsync(long userId, string newPassword);
    }
}
