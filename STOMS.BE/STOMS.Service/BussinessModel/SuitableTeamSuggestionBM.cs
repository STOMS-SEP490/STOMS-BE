namespace STOMS.Service.BussinessModel;

/// <summary>
/// Team suggestion item for suggest-team API: team info, leader, members, and counts by role matching session skills.
/// </summary>
public class SuitableTeamSuggestionBM
{
    public long TeamId { get; set; }
    public string TeamName { get; set; }
    public long? LeaderMemberId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public MemberSuggestionItemBM Leader { get; set; }
    public IReadOnlyList<MemberSuggestionItemBM> Members { get; set; }
    public int TotalTeacherCount { get; set; }
    public int TotalTaCount { get; set; }
    public int AvailableTeacherCount { get; set; }
    public int AvailableTaCount { get; set; }
    public int MatchingSkillTeacherCount { get; set; }
    public int MatchingSkillTaCount { get; set; }
    public List<TeamTopicItemBM> Topics { get; set; }

}
