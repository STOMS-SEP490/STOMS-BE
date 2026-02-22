

namespace STOMS.API.Models.RequestModel;

public class TeamSessionFilterRequest
{
    public long? TeamSessionId { get; set; }

    public long? TeamId { get; set; }

    public long? SessionId { get; set; }

    public int? TeachersRequired { get; set; }

    public int? TasRequired { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class TeamSessionCreateRequest
{
    public long TeamId { get; set; }

    public long SessionId { get; set; }

    public int TeachersRequired { get; set; }

    public int TasRequired { get; set; }
}

public class TeamSessionUpdateRequest
{
    public long TeamId { get; set; }

    public long SessionId { get; set; }

    public int TeachersRequired { get; set; }

    public int TasRequired { get; set; }
}
