

using STOMS.Repository.Models;

namespace STOMS.API.Models.ResponseModel;

public class AuditLogResponse

{
    public long LogId { get; set; }

    public long UserId { get; set; }

    public string Action { get; set; }

    public string EntityType { get; set; }

    public long? EntityId { get; set; }

    public string Description { get; set; }

    public DateTime? CreatedAt { get; set; }
    public MemberBorrowingResponse User { get; set; }

}
