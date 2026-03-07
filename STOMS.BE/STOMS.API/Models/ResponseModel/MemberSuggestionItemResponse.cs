namespace STOMS.API.Models.ResponseModel;

public class MemberSuggestionItemResponse
{
    public long MemberId { get; set; }
    public long UserId { get; set; }
    public string FullName { get; set; }
    public string RoleName { get; set; }
    public string AvatarUrl { get; set; }
}
