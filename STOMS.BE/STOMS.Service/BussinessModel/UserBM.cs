
namespace STOMS.Service.BussinessModel;

public class UserBM
{
    public long UserId { get; set; }

    public string Email { get; set; }

    public string PasswordHash { get; set; }

    /// <summary>Trong filter: null = lấy cả true và false; có giá trị = lọc theo IsActive.</summary>
    public bool? IsActive { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? LockedAt { get; set; }

    public long RoleId { get; set; }

    public  IReadOnlyList<AssignmentBM> AssignmentApprovedByUsers { get; set; } 

    public  IReadOnlyList<AssignmentBM> AssignmentAssignedByUsers { get; set; } 

    public  IReadOnlyList<AttachmentBM> Attachments { get; set; }

    public  IReadOnlyList<AuditLogBM> AuditLogs { get; set; }

    public  IReadOnlyList<AuthSessionBM> AuthSessions { get; set; }

    public  IReadOnlyList<ContractBM> Contracts { get; set; }
    public  MemberBM Member { get; set; }

    public IReadOnlyList<NotificationBM> Notifications { get; set; } 

    public IReadOnlyList<RequestBM> RequestApprovedByUsers { get; set; } 

    public IReadOnlyList<RequestBM> RequestSalesUsers { get; set; } 

    public IReadOnlyList<ReservationBM> Reservations { get; set; }

    public  RoleBM Role { get; set; }

    public IReadOnlyList<TaskReportBM> TaskReports { get; set; }

    public IReadOnlyList<TransactionBM> TransactionApprovedByUsers { get; set; } 

    public IReadOnlyList<TransactionBM> TransactionUsers { get; set; }
    public IReadOnlyList<UserDeviceBM> UserDevices { get; set; }

    public IReadOnlyList<UserSkillBM> UserSkills { get; set; } 
}