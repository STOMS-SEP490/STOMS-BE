using System.ComponentModel.DataAnnotations;

namespace STOMS.API.Models.RequestModel;

public class MemberFilterRequest
{
    public long? MemberId { get; set; }

    public long? UserId { get; set; }

    public long? TeamId { get; set; }

    public string? AvatarUrl { get; set; }

    public string? FullName { get; set; }

    public string? Phone { get; set; }

    public string? Address { get; set; }

    public string? Cin { get; set; }

    public string? BankCode { get; set; }

    public string? BankName { get; set; }

    public string? TaxNumber { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
    
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

}
public class MemberCreateRequest
{

    public long UserId { get; set; }

    public long TeamId { get; set; }

    public string? AvatarUrl { get; set; }

    public string FullName { get; set; }

    public string Phone { get; set; }

    public string Address { get; set; }

    public string Cin { get; set; }

    public string BankCode { get; set; }

    public string BankName { get; set; }

    public string TaxNumber { get; set; }

}


public class MemberUpdateRequest
{
    [Required(ErrorMessage = "Họ tên không được để trống")]
    [StringLength(120, ErrorMessage = "Họ tên tối đa 120 ký tự")]
    [RegularExpression(@"^(?!\s*$).+", ErrorMessage = "Họ tên không được để trống")]
    public string FullName { get; set; }

    [Required(ErrorMessage = "Số điện thoại không được để trống")]
    [StringLength(11, MinimumLength = 10, ErrorMessage = "Số điện thoại phải dài 10 hoặc 11 số")]
    [RegularExpression(@"^\d{10,11}$", ErrorMessage = "Số điện thoại chỉ được chứa chữ số")]
    public string Phone { get; set; }

    [StringLength(255, ErrorMessage = "Địa chỉ tối đa 255 ký tự")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "CCCD/CMND không được để trống")]
    [StringLength(12, ErrorMessage = "CCCD/CMND tối đa 12 ký tự")]
    [RegularExpression(@"^(\d{9}|\d{12})$", ErrorMessage = "CCCD/CMND phải gồm 9 hoặc 12 chữ số")]
    public string Cin { get; set; }

    [StringLength(30, ErrorMessage = "Mã ngân hàng tối đa 30 ký tự")]
    public string? BankCode { get; set; }

    [StringLength(30, ErrorMessage = "Tên ngân hàng tối đa 30 ký tự")]
    public string? BankName { get; set; }

    [StringLength(30, ErrorMessage = "Mã số thuế tối đa 30 ký tự")]
    public string? TaxNumber { get; set; }
}