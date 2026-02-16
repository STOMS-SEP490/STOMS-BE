

namespace STOMS.API.Models.RequestModel;

public class AuditLogFilterRequest

{
    public long? LogId { get; set; }

    public long? UserId { get; set; }

    public string? Action { get; set; }

    public string? EntityType { get; set; }

    public long? EntityId { get; set; }

    public string? Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

