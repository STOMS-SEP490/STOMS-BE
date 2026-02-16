
namespace STOMS.API.Models.RequestModel;

public class ReservationFilterRequest
{
    public long? ReservationId { get; set; }

    public long? CreatedByUserId { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public DateTime? CreatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class ReservationCreateRequest
{
    public long CreatedByUserId { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

}
public class ReservationUpdateRequest
{

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

}