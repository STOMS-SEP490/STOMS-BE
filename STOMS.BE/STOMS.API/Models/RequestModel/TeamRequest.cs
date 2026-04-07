

namespace STOMS.API.Models.RequestModel;

public class TeamFilterRequest
{
    public long? TeamId { get; set; }

    public string? TeamName { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? LeaderMemberId { get; set; }

    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class TeamCreateRequest
{

    public string TeamName { get; set; }

    public long? LeaderMemberId { get; set; }
}
public class TeamUpdateRequest
{

    public string TeamName { get; set; }

    public long? LeaderMemberId { get; set; }
}

public class TeamLeaderAssignRequest
{
    public long LeaderMemberId { get; set; }
}

public class TeamMemberAddRequest
{
    public long TeamId { get; set; }

    public IReadOnlyList<long> MemberIds { get; set; } = Array.Empty<long>();
}

public class TeamMemberRemoveRequest
{
    public IReadOnlyList<long> MemberIds { get; set; } = Array.Empty<long>();
}
public class RoleListFilterRequest
{

    public List<string>? Roles { get; set; }

}