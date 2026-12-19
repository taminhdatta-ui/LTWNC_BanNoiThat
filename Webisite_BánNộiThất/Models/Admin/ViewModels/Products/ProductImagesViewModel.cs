using System.ComponentModel.DataAnnotations;

namespace Website_BánNộiThất.Areas.Admin.ViewModels.Products;

public class ProductImagesViewModel
{
    public int MaSanPham { get; set; }
    public string TenSanPham { get; set; } = string.Empty;
    public string MaSku { get; set; } = string.Empty;

    [Display(Name = "Tải ảnh từ máy tính")]
    public IFormFile? UploadFile { get; set; }

    [StringLength(500, ErrorMessage = "Đường dẫn ảnh tối đa 500 ký tự.")]
    [Display(Name = "Hoặc nhập URL / đường dẫn ảnh")]
    public string? DuongDanAnh { get; set; }

    [Display(Name = "Đặt làm ảnh chính")]
    public bool LaAnhChinh { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Thứ tự hiển thị phải lớn hơn hoặc bằng 0.")]
    [Display(Name = "Thứ tự hiển thị")]
    public int ThuTuHienThi { get; set; }

    public string ReturnTo { get; set; } = "Edit";

    public string? Model3DUrl { get; set; }
    public List<string> Available3DFiles { get; set; } = new();

    public List<ProductImageItemViewModel> Images { get; set; } = new();
}

public class ProductImageItemViewModel
{
    public int MaHinhAnh { get; set; }
    public string DuongDanAnh { get; set; } = string.Empty;
    public bool LaAnhChinh { get; set; }
    public int ThuTuHienThi { get; set; }
}
