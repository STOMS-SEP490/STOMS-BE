using System.Collections.Generic;

namespace STOMS.Service.BussinessModel;

/// <summary>
/// Lightweight member info for suggest-team response.
/// </summary>
public class MemberSuggestionItemBM
{
    public long MemberId { get; set; }
    public long? UserId { get; set; }
    public string? Email { get; set; }
    public string FullName { get; set; }
    public string RoleName { get; set; }
    public string AvatarUrl { get; set; }
    public IReadOnlyList<MemberSuggestionSkillBM> Skills { get; set; }
    public bool IsScheduleConflict { get; set; }
    public string ScheduleConflictNote { get; set; }
    public IReadOnlyList<MemberConflictSessionBM> ConflictSessions { get; set; }
}
