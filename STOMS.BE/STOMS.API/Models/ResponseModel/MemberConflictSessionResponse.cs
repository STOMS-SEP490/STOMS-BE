using System;

namespace STOMS.API.Models.ResponseModel;

public class MemberConflictSessionResponse
{
    public long SessionId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string Status { get; set; }
}
