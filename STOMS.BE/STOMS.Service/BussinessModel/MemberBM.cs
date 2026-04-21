
namespace STOMS.Service.BussinessModel;

public  class MemberBM
{
    public long MemberId { get; set; }

    public long? UserId { get; set; }

    public string? Email { get; set; }

    public long TeamId { get; set; }

    public long? RoleId { get; set; }

    public long? UserRoleId { get; set; }

    public string AvatarUrl { get; set; }

    public string FullName { get; set; }

    public string Phone { get; set; }

    public string Address { get; set; }

    public string Cin { get; set; }

    public string BankCode { get; set; }

    public string BankName { get; set; }

    public string TaxNumber { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public IReadOnlyList<AssignmentBM> Assignments { get; set; }

    public IReadOnlyList<AttendanceBM> AttendanceAttendanceByMembers { get; set; } 

    public IReadOnlyList<AttendanceBM> AttendanceMembers { get; set; } 

    public IReadOnlyList<BorrowingBM> BorrowingBorrowedByMembers { get; set; }

    public IReadOnlyList<BorrowingBM> BorrowingLentByMembers { get; set; } 

    public IReadOnlyList<EquipmentBorrowingBM> EquipmentBorrowings { get; set; } 
    public  TeamBM Team { get; set; }

    public IReadOnlyList<TeamBM> Teams { get; set; } 

    public  UserBM User { get; set; }

    public IReadOnlyList<MemberSkillBM> MemberSkills { get; set; }
}