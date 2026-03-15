using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.BussinessModel
{
    public class DashboardWalletSummaryBM
    {
        public long WalletId { get; set; }

        public string WalletName { get; set; }

        public decimal Balance { get; set; }
        public string Description { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public decimal TotalContribution { get; set; }

        public decimal TotalExpense { get; set; }

        public int TotalContributionTransactions { get; set; }

        public int TotalExpenseTransactions { get; set; }

        public int TotalContributors { get; set; }

        public decimal AverageContribution { get; set; }
    }

    public class DashboardWalletBMRequest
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

    public class DashboardWalletMetricsBM
    {
        public long WalletId { get; set; }

        public string WalletName { get; set; }

        public decimal TotalContribution { get; set; }

        public double TotalContributionChangePercent { get; set; }

        public decimal TotalExpense { get; set; }

        public double TotalExpenseChangePercent { get; set; }

        public decimal NetAmount { get; set; }

        public double NetAmountChangePercent { get; set; }
    }
    public class DashboardWalletTopContributorsResultBM
    {
        public long WalletId { get; set; }

        public string WalletName { get; set; }

        public decimal TotalFund { get; set; }

        public List<DashboardWalletContributorBM> TopContributors { get; set; }
    }

    public class DashboardWalletTopContributorsBM
    {
        public long? WalletId { get; set; }

        public int Top { get; set; } = 5;

        public string? Range { get; set; }

        public DateTime? From { get; set; }

        public DateTime? To { get; set; }
    }

    public class DashboardWalletContributorBM
    {
        public long MemberId { get; set; }

        public long UserId { get; set; }

        public long RoleId { get; set; }

        public long? TeamId { get; set; }

        public string FullName { get; set; }

        public string Email { get; set; }

        public string AvatarUrl { get; set; }

        public string Phone { get; set; }

        public string Address { get; set; }

        public string Cin { get; set; }

        public string BankCode { get; set; }

        public string BankName { get; set; }

        public string TaxNumber { get; set; }

        public string TeamName { get; set; }

        public double TotalContribution { get; set; }
    }
}
