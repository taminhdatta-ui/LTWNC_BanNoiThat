using System.ComponentModel.DataAnnotations;

namespace Website_BánNộiThất.Areas.Admin.ViewModels.Suppliers;

public class SupplierViewModel
{
    public int MaNhaCungCap { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên nhà cung cấp.")]
    [StringLength(150, ErrorMessage = "Tên nhà cung cấp tối đa 150 ký tự.")]
    [Display(Name = "Tên nhà cung cấp")]
    public string TenNhaCungCap { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Tên người liên hệ tối đa 100 ký tự.")]
    [Display(Name = "Người liên hệ")]
    public string? NguoiLienHe { get; set; }

    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
    [StringLength(15, ErrorMessage = "Số điện thoại tối đa 15 ký tự.")]
    [Display(Name = "Số điện thoại")]
    public string? SoDienThoai { get; set; }

    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email tối đa 150 ký tự.")]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [StringLength(300, ErrorMessage = "Địa chỉ tối đa 300 ký tự.")]
    [Display(Name = "Địa chỉ")]
    public string? DiaChi { get; set; }

    [Display(Name = "Đang hoạt động")]
    public bool HoatDong { get; set; } = true;
}
