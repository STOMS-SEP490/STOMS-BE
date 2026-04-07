namespace STOMS.API.Models.ResponseModel
{
    public class DashboardContractSummaryResponse
    {
        public int TotalContracts { get; set; }

        public int PaidContracts { get; set; }

        public int UnpaidContracts { get; set; }

        public double PaidPercent { get; set; }

        public double UnpaidPercent { get; set; }
    }

    public class DashboardContractValueStatisticsResponse
    {
        public decimal TotalValue { get; set; }

        public decimal AverageValue { get; set; }

        public decimal HighestContractValue { get; set; }

        public decimal LowestContractValue { get; set; }

        public int TotalContracts { get; set; }
    }

    public class DashboardMemberContractItemResponse
    {
        public long ContractId { get; set; }

        public string ContractCode { get; set; }

        public decimal? Amount { get; set; }

        public bool? IsPaid { get; set; }

        public long SessionId { get; set; }

        public string SessionTitle { get; set; }

        public DateTime? CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }

    public class DashboardMemberContractSummaryResponse
    {
        public DashboardMemberInfoResponse Member { get; set; }

        public int TotalContracts { get; set; }

        public int PaidContracts { get; set; }

        public int UnpaidContracts { get; set; }

        public decimal PaidValue { get; set; }

        public decimal UnpaidValue { get; set; }

        public PagedResponse<DashboardMemberContractItemResponse> Contracts { get; set; }
    }

    public class DashboardMemberInfoResponse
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
    }
}
