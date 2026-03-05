
namespace STOMS.API.Models.RequestModel;

public class SubjectSkillFilterRequest
{
    public long? SubjectId { get; set; }

    public long? SkillId { get; set; }

    public DateTime? CreatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class SubjectSkillCreateRequest
{
    public long SubjectId { get; set; }

    public long SkillId { get; set; }
}

/// <summary>Gán nhiều kỹ năng (skill) cho một môn (subject).</summary>
public class SubjectSkillBulkCreateRequest
{
    public long SubjectId { get; set; }

    public List<long> SkillIds { get; set; } = new();
}

/// <summary>Gỡ một hoặc nhiều kỹ năng khỏi môn (subjectId lấy từ route).</summary>
public class SubjectSkillBulkRemoveRequest
{
    public List<long> SkillIds { get; set; } = new();
}