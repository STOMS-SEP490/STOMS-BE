

namespace STOMS.Service.BussinessModel;

public class TeamSessionBM
{
    public long TeamSessionId { get; set; }

    public long? TeamId { get; set; }

    public long? SessionId { get; set; }

    public int? TeachersRequired { get; set; }

    public int? TasRequired { get; set; }

    public  SessionBM Session { get; set; }

    public  TeamBM Team { get; set; }
}