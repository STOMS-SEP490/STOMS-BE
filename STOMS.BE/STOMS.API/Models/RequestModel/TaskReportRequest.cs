
namespace STOMS.API.Models.RequestModel;

public class TaskReportFilterRequest

{
    public long? TaskReportId { get; set; }

    public long? UserId { get; set; }

    public long? RequestId { get; set; }

    public long? SessionId { get; set; }

    public string? Title { get; set; }

    public string? Description { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

    public DateTime? CreatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class TaskReportCreateRequest

{

    public long? UserId { get; set; }

    public long? RequestId { get; set; }

    public long? SessionId { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

}

public class TaskReportUpdateRequest

{


    public long? RequestId { get; set; }

    public long? SessionId { get; set; }

    public string Title { get; set; }

    public string Description { get; set; }

    public DateTime? StartAt { get; set; }

    public DateTime? EndAt { get; set; }

}