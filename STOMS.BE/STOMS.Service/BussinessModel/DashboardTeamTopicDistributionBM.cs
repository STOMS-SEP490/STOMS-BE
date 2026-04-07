using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STOMS.Service.BussinessModel
{
    public class DashboardTeamTopicDistributionBM
    {
        public long TopicId { get; set; }

        public string TopicName { get; set; } = null!;

        public int TeamCount { get; set; }
    }
}
