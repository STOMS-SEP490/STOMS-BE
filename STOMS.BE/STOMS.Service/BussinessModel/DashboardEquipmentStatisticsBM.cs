using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.BussinessModel
{
    public class DashboardEquipmentStatisticsBM
    {
        public int TotalEquipment { get; set; }

        public int AvailableEquipment { get; set; }

        public int BorrowedEquipment { get; set; }

        public int DamagedEquipment { get; set; }

        public int LostEquipment { get; set; }

        public int UnavailableEquipment { get; set; }

        public double AvailablePercent { get; set; }

        public double BorrowedPercent { get; set; }

        public double DamagedPercent { get; set; }

        public double LostPercent { get; set; }

        public double UnavailablePercent { get; set; }
    }

    public class DashboardEquipmentCategoryDistributionBM
    {
        public long CategoryId { get; set; }

        public string CategoryName { get; set; } = null!;

        public int TotalEquipment { get; set; }

        public double Percent { get; set; }
    }
}
