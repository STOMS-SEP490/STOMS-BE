

namespace STOMS.API.Models.RequestModel;

public class CategoryFilterRequest
{
    public long? CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public string? Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class CategoryCreateRequest
{

    public string CategoryName { get; set; }

    public string Description { get; set; }

}
public class CategoryUpdateRequest
{

    public string CategoryName { get; set; }

    public string Description { get; set; }

}