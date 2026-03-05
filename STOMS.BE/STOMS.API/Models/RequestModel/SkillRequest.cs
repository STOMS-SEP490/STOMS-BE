

namespace STOMS.API.Models.RequestModel;

public class SkillFilterRequest
{
    public long? SkillId { get; set; }

    public string? SkillName { get; set; }

    public string? Description { get; set; }

    public DateTime? CreatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class SkillCreateRequest
{

    public string SkillName { get; set; }

    public string Description { get; set; }

}

public class SkillUpdateRequest
{

    public string SkillName { get; set; }

    public string Description { get; set; }

}