

namespace STOMS.Service.BussinessModel;

public  class TeamBM
{
    public long TeamId { get; set; }

    public string TeamName { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? LeaderMemberId { get; set; }

    public  MemberBM LeaderMember { get; set; }

    /// <summary>Tổng số member có team_id = TeamId (đếm từ DB).</summary>
    public int TotalMembers { get; set; }

    public IReadOnlyList<MemberBM> Members { get; set; }

    public IReadOnlyList<TeamSessionBM> TeamSessions { get; set; } 

    public IReadOnlyList<TeamTopicBM> TeamTopics { get; set; }
}

public class TeamDetailBM
{
    public long TeamId { get; set; }

    public string TeamName { get; set; }

    public List<TeamMemberBM> Members { get; set; }

    public List<TeamTopicItemBM> Topics { get; set; }
}

public class TeamMemberBM
{
    public long MemberId { get; set; }

    public long UserId { get; set; }
    public long RoleId { get; set; }

    public long? TeamId { get; set; }

    public string AvatarUrl { get; set; }

    public string FullName { get; set; }

    public string Phone { get; set; }

    public string Address { get; set; }

    public string Cin { get; set; }

    public string BankCode { get; set; }

    public string BankName { get; set; }

    public string TaxNumber { get; set; }

    public string Email { get; set; }
}

public class TeamTopicItemBM
{
    public long TopicId { get; set; }

    public string TopicName { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CreatedAt { get; set; }


}