using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.BussinessModel
{
    public class DashboardSkillStatisticsBM
    {
        public int TotalSkills { get; set; }

        public int ActiveSkills { get; set; }

        public double AverageSkillsPerMember { get; set; }

        public string? TopSkillName { get; set; }

        public int TopSkillUsageCount { get; set; }

        public List<SkillDistributionItemBM> SkillDistribution { get; set; } = new();
    }

    public class SkillDistributionItemBM
    {
        public long SkillId { get; set; }

        public string SkillName { get; set; }

        public int MemberCount { get; set; }
    }
}
