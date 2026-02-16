
using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class UserSkillResponse
{
    public long UserId { get; set; }

    public long SkillId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public SkillResponse Skill { get; set; }

    public UserResponse User { get; set; }
}