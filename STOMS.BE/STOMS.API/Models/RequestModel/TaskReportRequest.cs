
namespace STOMS.API.Models.RequestModel;

using Microsoft.AspNetCore.Http;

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

public class TaskReportSubmitExpenseItemRequest
{
    public decimal Amount { get; set; }
    public string Description { get; set; }

    /// <summary>
    /// Index của file trong danh sách PaymentImgs (0-based). Null nếu expense không có ảnh.
    /// </summary>
    public int? PaymentImgIndex { get; set; }
}

public class TaskReportSubmitRequest
{
    public long? RequestId { get; set; }
    public long? SessionId { get; set; }

    public string Title { get; set; }
    public string Description { get; set; }
    public DateTime? StartAt { get; set; }
    public DateTime? EndAt { get; set; }

    /// <summary>
    /// JSON array của expenses: [{ amount, description, paymentImgIndex? }, ...]
    /// </summary>
    public string? ExpensesJson { get; set; }

    /// <summary>
    /// Danh sách file ảnh chuyển khoản. Expense trỏ tới file bằng PaymentImgIndex.
    /// </summary>
    public List<IFormFile>? PaymentImgs { get; set; }
}