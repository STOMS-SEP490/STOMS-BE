using Microsoft.AspNetCore.Mvc;
using STOMS.Service.BussinessModel;

namespace STOMS.API.Models.RequestModel
{
    public class DashboardWalletRequest
    {
        public long? WalletId { get; set; }

        /// <summary>
        /// Preset range: Today, This Week, This Month, Last 3 Months, Last 6 Months, 1 Year
        /// If provided, it takes precedence over From/To.
        /// </summary>
        public string? Range { get; set; }

        /// <summary>Custom range start (inclusive)</summary>
        public DateTime? From { get; set; }

        /// <summary>Custom range end (inclusive)</summary>
        public DateTime? To { get; set; }
    }

    public class DashboardWalletTopContributorsRequest
    {
        public long? WalletId { get; set; }

        public int Top { get; set; } = 5;

        public string? Range { get; set; }

        public DateTime? From { get; set; }

        public DateTime? To { get; set; }
    }


}
