using STOMS.Service.Common;
using System;

namespace STOMS.Service.BussinessModel;

public class DashboardTeachingHistoryItemBM
{
    public long SessionId { get; set; }
    public string SessionName { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string Location { get; set; } = string.Empty;
    public bool? IsOnline { get; set; }
    public StaffRole? Role { get; set; } 
    public SessionStatus Status { get; set; } 

}

