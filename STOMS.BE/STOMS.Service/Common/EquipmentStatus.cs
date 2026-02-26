using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Common
{
    /// <summary>
    /// Equipment.status (SMALLINT):
    /// 1 - AVAILABLE
    /// 2 - BORROWED
    /// 3 - DAMAGED
    /// 4 - LOST
    /// 5 - UNAVAILABLE
    /// </summary>
    public enum EquipmentStatus : short
    {
        Available = 1,
        Borrowed = 2,
        Damaged = 3,
        Lost = 4,
        Unavailable = 5
    }
}
