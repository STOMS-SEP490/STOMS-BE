using System;
using STOMS.Service.Common;

namespace STOMS.Service.BussinessModel;

public class MemberConflictSessionBM
{
    public long SessionId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public SessionStatus Status { get; set; }
}
