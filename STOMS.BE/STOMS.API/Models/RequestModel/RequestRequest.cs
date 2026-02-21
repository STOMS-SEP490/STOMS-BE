
namespace STOMS.API.Models.RequestModel;

public class RequestFilterRequest
{
    public long? RequestId { get; set; }

    public long? SalesUserId { get; set; }

    public long? SubjectId { get; set; }

    public long? CourseId { get; set; }

    public long? EventId { get; set; }

    public DateOnly? StartDate { get; set; }

    public int? SessionsRequired { get; set; }

    public string? RequestCode { get; set; }

    public string? RequestName { get; set; }

    public string? CustomerName { get; set; }

    public string? Note { get; set; }

    public string? Reason { get; set; }

    public string? Status { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByUserId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class RequestCreateRequest
{
    public long SalesUserId { get; set; }

    public long SubjectId { get; set; }

    public long CourseId { get; set; }

    public long EventId { get; set; }

    public DateOnly StartDate { get; set; }

    public int SessionsRequired { get; set; }

    public string RequestCode { get; set; }

    public string RequestName { get; set; }

    public string CustomerName { get; set; }

    public string? Note { get; set; }

    public string Status { get; set; }

}



public class RequestUpdateRequest
{
  
    public long SalesUserId { get; set; }

    public long SubjectId { get; set; }

    public long CourseId { get; set; }

    public long EventId { get; set; }

    public DateOnly StartDate { get; set; }

    public int SessionsRequired { get; set; }

    public string RequestCode { get; set; }

    public string RequestName { get; set; }

    public string CustomerName { get; set; }

    public string? Note { get; set; }

    public string Reason { get; set; }

    public string Status { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public long? ApprovedByUserId { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

public class RequestCancelRequest
{
    public string? Reason { get; set; }
}

public class RequestApproveRequest
{
    public long? ApprovedByUserId { get; set; }
}