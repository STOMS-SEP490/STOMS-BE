

namespace STOMS.Service.BussinessModel;

public  class TeamBM
{
    public long TeamId { get; set; }

    public string TeamName { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? LeaderMemberId { get; set; }

    public  MemberBM LeaderMember { get; set; }

    public IReadOnlyList<MemberBM> Members { get; set; }

    public IReadOnlyList<TeamSessionBM> TeamSessions { get; set; } 

    public IReadOnlyList<TeamTopicBM> TeamTopics { get; set; }
}