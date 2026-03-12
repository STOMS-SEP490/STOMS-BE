namespace STOMS.API.Models.ResponseModel
{
    public class DashboardTeamTopicDistributionResponse
    {
        public long TopicId { get; set; }

        public string TopicName { get; set; } = null!;

        public int TeamCount { get; set; }
    }
}
