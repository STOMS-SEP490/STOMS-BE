using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.Common
{
    public static class EquipmentBorrowingStatusHelper
    {
        public static bool IsValid(string status)
        {
            return Enum.TryParse(typeof(EquipmentStatus),
                status,
                true,
                out _);
        }

        public static string Normalize(string status)
        {
            return status.Trim().ToUpper();
        }
    }
}
