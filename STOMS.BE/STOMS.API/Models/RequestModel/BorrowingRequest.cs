
namespace STOMS.API.Models.RequestModel;

public class BorrowingFilterRequest
{
    public long? BorrowingId { get; set; }

    public string? Status { get; set; }

    public string? Description { get; set; }

    public string? Note { get; set; }

    public long? BorrowedByMemberId { get; set; }

    public long? LentByMemberId { get; set; }

    public DateTime? ReturnedDueDate { get; set; }

    public DateTime? CreatedAt { get; set; }

    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
public class BorrowingCreateRequest
{

    public string Status { get; set; }

    public string Description { get; set; }

    public string Note { get; set; }

    public long BorrowedByMemberId { get; set; }

    public long LentByMemberId { get; set; }

    public DateTime? ReturnedDueDate { get; set; }

}

public class BorrowingUpdateRequest
{

    public string Status { get; set; }

    public string Note { get; set; }

}