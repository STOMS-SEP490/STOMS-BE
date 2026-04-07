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
        Task<IReadOnlyList<UserBM>> CreateBulkAsync(long roleId, IReadOnlyList<UserBulkItemBM> items, long userId);
        Task<UserBM?> SetActiveAsync(long userId, bool isActive, long actorUserId);
        Task<IReadOnlyList<UserBM>> AssignRoleAsync(long roleId, IReadOnlyList<long> userIds, long currentUserId);
        Task<UserBM?> ChangePasswordAsync(string oldPassword, string newPassword, long userId);
    }
}
