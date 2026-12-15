
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Admin_BanNoiThat_MVC.ViewModels.Products;

public class ProductViewModel
{
    public int MaSanPham { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm.")]
    [StringLength(200)]
    [Display(Name = "Tên sản phẩm")]
    public string TenSanPham { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mã SKU.")]
    [StringLength(50)]
    [Display(Name = "Mã SKU")]
    public string MaSku { get; set; } = string.Empty;

    [StringLength(250)]
    [Display(Name = "Đường dẫn")]
    public string DuongDan { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
    [Display(Name = "Danh mục")]
    public int MaDanhMuc { get; set; }

    [Display(Name = "Nhà cung cấp")]
    public int? MaNhaCungCap { get; set; }

    [StringLength(100)]
    [Display(Name = "Chất liệu")]
    public string? ChatLieu { get; set; }

    [StringLength(50)]
    [Display(Name = "Màu sắc")]
    public string? MauSac { get; set; }

    [Display(Name = "Chiều dài (cm)")]
    public decimal? ChieuDaiCm { get; set; }

    [Display(Name = "Chiều rộng (cm)")]
    public decimal? ChieuRongCm { get; set; }

    [Display(Name = "Chiều cao (cm)")]
    public decimal? ChieuCaoCm { get; set; }

    [Display(Name = "Cân nặng (kg)")]
    public decimal? CanNangKg { get; set; }

    [Range(0, 120)]
    [Display(Name = "Bảo hành (tháng)")]
    public int BaoHanhThang { get; set; } = 12;

    [Range(typeof(decimal), "0.01", "9999999999999999")]
    [Display(Name = "Giá nhập")]
    public decimal GiaNhap { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999")]
    [Display(Name = "Giá bán")]
    public decimal GiaBan { get; set; }

    [Range(typeof(decimal), "0", "100")]
    [Display(Name = "Phần trăm giảm (%)")]
    public decimal PhanTramGiam { get; set; }

    [Display(Name = "Trạng thái")]
    public byte TrangThai { get; set; } = 1;

    [Display(Name = "Mô tả")]
    public string? MoTa { get; set; }

    public List<SelectListItem> DanhSachDanhMuc { get; set; } = new();
    public List<SelectListItem> DanhSachNhaCungCap { get; set; } = new();
}
