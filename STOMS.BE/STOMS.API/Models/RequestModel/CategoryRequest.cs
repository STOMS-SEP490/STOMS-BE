

using System.ComponentModel.DataAnnotations;

namespace STOMS.API.Models.RequestModel;

public class CategoryFilterRequest
{

    public string? CategoryName { get; set; }

    public string? Description { get; set; }

    public DateTime? CreatedAt { get; set; }

    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}

public class CategoryCreateRequest
{
    [Required(ErrorMessage = "CategoryName là bắt buộc")]
    [MaxLength(255, ErrorMessage = "CategoryName tối đa 255 ký tự")]
    public string CategoryName { get; set; }

    [Required(ErrorMessage = "Description là bắt buộc")]
    [MaxLength(255, ErrorMessage = "Description tối đa 255 ký tự")]
    public string Description { get; set; }
}

public class CategoryUpdateRequest
{

    [Required(ErrorMessage = "CategoryName là bắt buộc")]
    [MaxLength(255, ErrorMessage = "CategoryName tối đa 255 ký tự")]
    public string CategoryName { get; set; }

    [Required(ErrorMessage = "Description là bắt buộc")]
    [MaxLength(255, ErrorMessage = "Description tối đa 255 ký tự")]
    public string Description { get; set; }

}