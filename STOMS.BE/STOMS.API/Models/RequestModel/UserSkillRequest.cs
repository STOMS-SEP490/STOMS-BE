
namespace STOMS.API.Models.RequestModel;

public class UserSkillFilterRequest
{
    public long? UserId { get; set; }

    public long? SkillId { get; set; }

    public DateTime? CreatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class UserSkillCreateRequest
{
    public long UserId { get; set; }

    public long SkillId { get; set; }

}