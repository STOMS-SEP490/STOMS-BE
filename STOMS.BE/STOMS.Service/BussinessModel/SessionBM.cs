
using STOMS.Service.Common;

namespace STOMS.Service.BussinessModel;

public  class SessionBM
{
    public long SessionId { get; set; }

    public long RequestId { get; set; }

    public int SessionNo { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public string Notes { get; set; }

    public SessionStatus Status { get; set; }

    public long? SubjectSessionId { get; set; }

    public long? EventSessionId { get; set; }

    public int? TeachersRequired { get; set; }

    public int? TasRequired { get; set; }

    public string Location { get; set; }

    public bool? IsOnline { get; set; }

    public long? BorrowingId { get; set; }

    public long? ReservationId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public  IReadOnlyList<AssignmentBM> Assignments { get; set; } 

    public  IReadOnlyList<AttendanceBM> Attendances { get; set; } 

    public  BorrowingBM Borrowing { get; set; }

    public  IReadOnlyList<ContractBM> Contracts { get; set; } 

    public  EventSessionBM EventSession { get; set; }

    public  RequestBM Request { get; set; }

    public  ReservationBM Reservation { get; set; }

    public  SubjectSessionBM SubjectSession { get; set; }

    public IReadOnlyList<TaskReportBM> TaskReports { get; set; } 

    public IReadOnlyList<TeamSessionBM> TeamSessions { get; set; } 
}

public class CancelSessionsBM
{
    public List<long> SessionIds { get; set; } = new();
}   