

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
    [Required(ErrorMessage = "Tên danh mục là bắt buộc.")]
    [MaxLength(255, ErrorMessage = "Tên danh mục tối đa 255 ký tự.")]
    public string CategoryName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mô tả là bắt buộc.")]
    [MaxLength(255, ErrorMessage = "Mô tả tối đa 255 ký tự.")]
    public string Description { get; set; } = string.Empty;
}

public class CategoryUpdateRequest
{

    [Required(ErrorMessage = "Tên danh mục là bắt buộc.")]
    [MaxLength(255, ErrorMessage = "Tên danh mục tối đa 255 ký tự.")]
    public string CategoryName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mô tả là bắt buộc.")]
    [MaxLength(255, ErrorMessage = "Mô tả tối đa 255 ký tự.")]
    public string Description { get; set; } = string.Empty;

}