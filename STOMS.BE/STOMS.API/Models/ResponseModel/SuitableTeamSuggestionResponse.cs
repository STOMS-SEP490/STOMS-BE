namespace STOMS.API.Models.ResponseModel;

public class SuitableTeamSuggestionResponse
{
    public long TeamId { get; set; }
    public string TeamName { get; set; }
    public long? LeaderMemberId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public MemberSuggestionItemResponse Leader { get; set; }
    public IReadOnlyList<MemberSuggestionItemResponse> Members { get; set; }
    public int TotalTeacherCount { get; set; }
    public int TotalTaCount { get; set; }
    public int AvailableTeacherCount { get; set; }
    public int AvailableTaCount { get; set; }
    public int MatchingSkillTeacherCount { get; set; }
    public int MatchingSkillTaCount { get; set; }
    public List<TeamTopicItem> Topics { get; set; }

}
