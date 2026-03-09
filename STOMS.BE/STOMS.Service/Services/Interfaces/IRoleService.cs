using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;

namespace STOMS.Service.Services.Interfaces
{
    public interface IRoleService : ICrudService<RoleBM>
    {
        /// <summary>
        /// Kiểm tra xem có user nào đang sử dụng role này không.
        /// </summary>
        Task<bool> HasAnyUserAsync(long roleId);
    }
}
