
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Website_BánNộiThất.Areas.Admin.ViewModels;

public class DanhMucViewModel
{
    public int MaDanhMuc { get; set; }

    [Display(Name = "Danh mục cha")]
    public int? MaDanhMucCha { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên danh mục.")]
    [StringLength(100, ErrorMessage = "Tên danh mục tối đa 100 ký tự.")]
    [Display(Name = "Tên danh mục")]
    public string TenDanhMuc { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Đường dẫn")]
    public string DuongDan { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Mô tả")]
    public string? MoTa { get; set; }

    [StringLength(500)]
    [Display(Name = "Đường dẫn ảnh")]
    public string? DuongDanAnh { get; set; }

    [Display(Name = "Thứ tự hiển thị")]
    [Range(0, int.MaxValue, ErrorMessage = "Thứ tự phải lớn hơn hoặc bằng 0.")]
    public int ThuTuHienThi { get; set; }

    [Display(Name = "Trạng thái hoạt động")]
    public bool HoatDong { get; set; } = true;

    public string? TenDanhMucCha { get; set; }

    public List<SelectListItem> DanhSachDanhMucCha { get; set; } = new();
}
