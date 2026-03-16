using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.BussinessModel
{
    public class DashboardRequestSummaryBM
    {
        public int TotalRequests { get; set; }

        public int PendingRequests { get; set; }

        public int RejectedRequests { get; set; }

        public int ApprovedRequests { get; set; }

        public int AssigningRequests { get; set; }

        public int PublishedRequests { get; set; }

        public int CompletedRequests { get; set; }

        public int CancelledRequests { get; set; }
    }

}
