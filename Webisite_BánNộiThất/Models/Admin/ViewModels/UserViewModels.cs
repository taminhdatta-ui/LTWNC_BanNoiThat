
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Website_BánNộiThất.Areas.Admin.ViewModels;

public class UserEditViewModel
{
    public int MaNguoiDung { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100)]
    [Display(Name = "Họ và tên")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
    [StringLength(15)]
    [Display(Name = "Số điện thoại")]
    public string SoDienThoai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn vai trò.")]
    [Display(Name = "Vai trò")]
    public int MaVaiTro { get; set; }

    [Range(0, 255)]
    [Display(Name = "Trạng thái")]
    public byte TrangThai { get; set; }

    [StringLength(500)]
    [Display(Name = "Ảnh đại diện")]
    public string? AnhDaiDien { get; set; }

    public IEnumerable<SelectListItem> DanhSachVaiTro { get; set; }
        = new List<SelectListItem>();
}
