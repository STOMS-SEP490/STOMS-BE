namespace STOMS.API.Models.ResponseModel
{
    public class DashboardSkillStatisticsResponse
    {
        public int TotalSkills { get; set; }

        public int ActiveSkills { get; set; }

        public double AverageSkillsPerMember { get; set; }

        public string? TopSkillName { get; set; }

        public int TopSkillUsageCount { get; set; }

        public List<SkillDistributionItem> SkillDistribution { get; set; } = new();
    }

    public class SkillDistributionItem
    {
        public long SkillId { get; set; }

        public string SkillName { get; set; }

        public int MemberCount { get; set; }
    }
}
