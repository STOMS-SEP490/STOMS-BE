using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Common
{
    /// <summary>
    /// EquipmentBorrowings.status (SMALLINT):
    /// 1 - BORROWED
    /// 2 - RETURNED
    /// 3 - DAMAGED
    /// 4 - LOST
    /// </summary>
    public enum EquipmentBorrowingStatus : short
    {
        Borrowed = 1,
        Returned = 2,
        Damaged = 3,
        Lost = 4
    }
}
