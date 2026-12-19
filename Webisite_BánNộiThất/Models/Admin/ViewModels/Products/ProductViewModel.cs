using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Website_BánNộiThất.Areas.Admin.ViewModels.Products;

public class ProductViewModel
{
    public int MaSanPham { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm.")]
    [StringLength(200, ErrorMessage = "Tên sản phẩm tối đa 200 ký tự.")]
    [Display(Name = "Tên sản phẩm")]
    public string TenSanPham { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mã SKU.")]
    [StringLength(50, ErrorMessage = "Mã SKU tối đa 50 ký tự.")]
    [Display(Name = "Mã SKU")]
    public string MaSku { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "Đường dẫn tối đa 250 ký tự.")]
    [Display(Name = "Đường dẫn")]
    public string DuongDan { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
    [Display(Name = "Danh mục")]
    public int MaDanhMuc { get; set; }

    [Display(Name = "Nhà cung cấp")]
    public int? MaNhaCungCap { get; set; }

    [StringLength(100, ErrorMessage = "Chất liệu tối đa 100 ký tự.")]
    [Display(Name = "Chất liệu")]
    public string? ChatLieu { get; set; }

    [StringLength(50, ErrorMessage = "Màu sắc tối đa 50 ký tự.")]
    [Display(Name = "Màu sắc")]
    public string? MauSac { get; set; }

    [Range(typeof(decimal), "0.01", "999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "Chiều dài phải lớn hơn 0.")]
    [Display(Name = "Chiều dài (cm)")]
    public decimal? ChieuDaiCm { get; set; }

    [Range(typeof(decimal), "0.01", "999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "Chiều rộng phải lớn hơn 0.")]
    [Display(Name = "Chiều rộng (cm)")]
    public decimal? ChieuRongCm { get; set; }

    [Range(typeof(decimal), "0.01", "999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "Chiều cao phải lớn hơn 0.")]
    [Display(Name = "Chiều cao (cm)")]
    public decimal? ChieuCaoCm { get; set; }

    [Range(typeof(decimal), "0.01", "999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "Cân nặng phải lớn hơn 0.")]
    [Display(Name = "Cân nặng (kg)")]
    public decimal? CanNangKg { get; set; }

    [Range(0, 120, ErrorMessage = "Bảo hành từ 0 đến 120 tháng.")]
    [Display(Name = "Bảo hành (tháng)")]
    public int BaoHanhThang { get; set; } = 12;

    [Range(typeof(decimal), "0", "9999999999999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Giá nhập phải lớn hơn hoặc bằng 0.")]
    [Display(Name = "Giá nhập")]
    public decimal GiaNhap { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Giá bán phải lớn hơn 0.")]
    [Display(Name = "Giá bán")]
    public decimal GiaBan { get; set; }

    [Range(typeof(decimal), "0", "100", ParseLimitsInInvariantCulture = true, ErrorMessage = "Phần trăm giảm từ 0 đến 100%.")]
    [Display(Name = "Phần trăm giảm (%)")]
    public decimal PhanTramGiam { get; set; }

    [Range(0, 2, ErrorMessage = "Trạng thái sản phẩm không hợp lệ.")]
    [Display(Name = "Trạng thái")]
    public byte TrangThai { get; set; } = 1;

    [Display(Name = "Mô tả")]
    public string? MoTa { get; set; }

    public List<SelectListItem> DanhSachDanhMuc { get; set; } = new();
    public List<SelectListItem> DanhSachNhaCungCap { get; set; } = new();
    public ProductImagesViewModel ImageManager { get; set; } = new();
}
