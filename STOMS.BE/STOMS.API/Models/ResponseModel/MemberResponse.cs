
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class MemberResponse
{
    public long MemberId { get; set; }

    public long? UserId { get; set; }

    public long TeamId { get; set; }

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

    public  IReadOnlyList<AssignmentResponse> Assignments { get; set; } 

    public  TeamResponse Team { get; set; }


    // Email lấy từ Member.Email (fallback User.Email) — không trả toàn bộ User object
    public string? Email { get; set; }

    public bool IsActive { get; set; }

    public DateTime? UserCreatedAt { get; set; }

    public DateTime? UserUpdatedAt { get; set; }

    public DateTime? UserLockedAt { get; set; }

    public long? RoleId { get; set; }

 public List<MemberSkillItem> Skills { get; set; } = new List<MemberSkillItem>();

}