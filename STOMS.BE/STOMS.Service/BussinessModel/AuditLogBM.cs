

using STOMS.Service.Common;

namespace STOMS.Service.BussinessModel;

public  class AuditLogBM

{
    public long LogId { get; set; }

    public long UserId { get; set; }

    public string Action { get; set; }

    public AuditEntityType EntityType { get; set; }

    public long? EntityId { get; set; }

    public string Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  UserBM User { get; set; }
}

public class AuditLogFilterBM
{
    public long? LogId { get; set; }

    public long? UserId { get; set; }

    public AuditEntityType? EntityType { get; set; }

    public long? EntityId { get; set; }

    public string? Action { get; set; }

    public string? Description { get; set; }

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;
}