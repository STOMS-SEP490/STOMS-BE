namespace STOMS.Service.BussinessModel;

/// <summary>
/// Lightweight member info for suggest-team response.
/// </summary>
public class MemberSuggestionItemBM
{
    public long MemberId { get; set; }
    public long UserId { get; set; }
    public string FullName { get; set; }
    public string RoleName { get; set; }
    public string AvatarUrl { get; set; }
}
