using STOMS.Service.BussinessModel;
using STOMS.Service.Services.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
