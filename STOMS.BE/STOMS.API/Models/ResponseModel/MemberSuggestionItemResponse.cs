using System.Collections.Generic;

namespace STOMS.API.Models.ResponseModel;

public class MemberSuggestionItemResponse
{
    public long MemberId { get; set; }
    public long UserId { get; set; }
    public string Email { get; set; }
    public string FullName { get; set; }
    public string RoleName { get; set; }
    public string AvatarUrl { get; set; }
    public IReadOnlyList<MemberSuggestionSkillResponse> Skills { get; set; }
    public bool IsScheduleConflict { get; set; }
    public string ScheduleConflictNote { get; set; }
    public IReadOnlyList<MemberConflictSessionResponse> ConflictSessions { get; set; }
}
