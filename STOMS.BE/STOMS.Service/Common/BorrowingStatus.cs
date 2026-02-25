using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Common
{
    /// <summary>
    /// Borrowings.status (SMALLINT):
    /// 1 - BORROWED
    /// 2 - PARTIAL_RETURNED
    /// 3 - RETURNED
    /// 4 - OVERDUE
    /// </summary>
    public enum BorrowingStatus : short
    {
        Borrowed = 1,
        PartialReturned = 2,
        Returned = 3,
        Overdue = 4
    }
}
