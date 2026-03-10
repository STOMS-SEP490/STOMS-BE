using STOMS.Service.Common;
using System;

namespace STOMS.Service.BussinessModel;

public class DashboardTeachingHistoryItemBM
{
    public long SessionId { get; set; }
    public int SessionNo { get; set; }
    public string SessionTitle { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string Location { get; set; } = string.Empty;
    public bool? IsOnline { get; set; }
    public StaffRole? Role { get; set; } 
    public SessionStatus Status { get; set; }
    public RequestBM? Request { get; set; }

    public ContractBM? Contract { get; set; }
}

