using System.Collections.Generic;

namespace STOMS.API.Models.ResponseModel;

public class SuggestedStaffResponse
{
    public long MemberId { get; set; }
    public long? UserId { get; set; }
    public string? Email { get; set; }
    public string FullName { get; set; }
    public string? Phone { get; set; }
    public long? RoleId { get; set; }
    public string RoleName { get; set; }
    public long? TeamId { get; set; }
    public string? TeamName { get; set; }
    public string AvatarUrl { get; set; }
    public IReadOnlyList<MemberSuggestionSkillResponse> Skills { get; set; }
    public int SkillMatchCount { get; set; }
    public int AssignmentCountIn30Days { get; set; }
}
