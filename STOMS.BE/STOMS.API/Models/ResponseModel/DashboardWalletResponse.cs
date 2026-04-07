namespace STOMS.API.Models.ResponseModel
{
    public class DashboardWalletSummaryResponse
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

    public class DashboardWalletMetricsResponse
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

    public class DashboardWalletTopContributorsResponse
    {
        public long WalletId { get; set; }

        public string WalletName { get; set; }

        public decimal TotalFund { get; set; }

        public List<DashboardWalletContributorResponse> TopContributors { get; set; }
    }
    public class DashboardWalletContributorResponse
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
