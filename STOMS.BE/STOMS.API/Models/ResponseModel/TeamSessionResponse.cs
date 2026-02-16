

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class TeamSessionResponse
{
    public long TeamSessionId { get; set; }

    public long? TeamId { get; set; }

    public long? SessionId { get; set; }

    public int? TeachersRequired { get; set; }

    public int? TasRequired { get; set; }

    public SessionResponse Session { get; set; }

    public TeamResponse Team { get; set; }

}