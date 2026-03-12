using System.Collections.Generic;

namespace STOMS.API.Models.RequestModel;

public class MemberSkillFilterRequest
{
    public long? MemberId { get; set; }
    public long? SkillId { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class MemberSkillCreateRequest
{
    public long MemberId { get; set; }
    public long SkillId { get; set; }
}

/// <summary>Gán nhiều skill cho một member.</summary>
public class MemberSkillBulkCreateRequest
{
    public long MemberId { get; set; }
    public List<long> SkillIds { get; set; } = new();
}

/// <summary>Body cho bulk activate/deactivate nhiều skill của một member (giống SubjectSkillBulkRemoveRequest).</summary>
public class MemberSkillBulkSkillIdsRequest
{
    public List<long> SkillIds { get; set; } = new();
}
