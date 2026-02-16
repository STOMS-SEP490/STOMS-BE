

namespace STOMS.Service.BussinessModel;

public  class AuditLogBM

{
    public long LogId { get; set; }

    public long UserId { get; set; }

    public string Action { get; set; }

    public string EntityType { get; set; }

    public long? EntityId { get; set; }

    public string Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    public  UserBM User { get; set; }
}