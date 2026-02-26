
namespace STOMS.Service.BussinessModel;

/// <summary>Một phần tử khi tạo user bulk: email + thông tin member tùy chọn.</summary>
public class UserBulkItemBM
{
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public long? TeamId { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Cin { get; set; }
    public string? BankCode { get; set; }
    public string? BankName { get; set; }
    public string? TaxNumber { get; set; }
}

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
}