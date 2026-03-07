

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class TeamResponse
{
    public long TeamId { get; set; }

    public string TeamName { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? LeaderMemberId { get; set; }

    public string LeaderMemberName { get; set; }

    public IReadOnlyList<TeamSessionResponse> TeamSessions { get; set; }
    public IReadOnlyList<TeamTopicResponse> TeamTopics { get; set; } 

}