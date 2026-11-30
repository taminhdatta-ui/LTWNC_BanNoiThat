using System.ComponentModel.DataAnnotations;
using Website_BánNộiThất.Models.Entities;

namespace Website_BánNộiThất.Models.ViewModels;

public class HomeViewModel
{
    public List<DanhMuc> PopularCategories { get; set; } = new();
    public List<ProductCardVm> FeaturedProducts { get; set; } = new();
    public List<ProductCardVm> HeroHotspotProducts { get; set; } = new();
}

public class ProductCardVm
{
    public int MaSanPham { get; set; }
    public string MaSKU { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public string DuongDan { get; set; } = string.Empty;
    public string TenDanhMuc { get; set; } = string.Empty;
    public string? MoTaNgan { get; set; }
    public string? ChatLieu { get; set; }
    public string? MauSac { get; set; }
    public string? KichThuoc { get; set; }
    public decimal GiaBan { get; set; }
    public decimal PhanTramGiam { get; set; }
    public decimal GiaBanCuoi { get; set; }
    public string AnhChinh { get; set; } = "/images/products/SF-001.jpg";
    public double SaoTrungBinh { get; set; }
    public int SoDanhGia { get; set; }
    public int TongKhaDung { get; set; }
}

public class ProductCatalogVm
{
    public List<ProductCardVm> Products { get; set; } = new();
    public List<DanhMuc> Categories { get; set; } = new();
    public string? Search { get; set; }
    public string? CategorySlug { get; set; }
    public string? Sort { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool OnlySale { get; set; }
}

public class ProductDetailVm
{
    public SanPham Product { get; set; } = null!;
    public List<string> GalleryImages { get; set; } = new();
    public string? Model3DUrl { get; set; }
    public int TonKhaDung { get; set; }
    public double SaoTrungBinh { get; set; }
    public int SoDanhGia { get; set; }
    public Dictionary<int, int> StarDistribution { get; set; } = new();
    public List<DanhGia> Reviews { get; set; } = new();
    public List<ProductCardVm> RelatedProducts { get; set; } = new();
    public bool IsWishlisted { get; set; }
    public bool CanReview { get; set; }
    public bool HasReviewed { get; set; }
}

public class LoginVm
{
    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class RegisterVm
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
    [RegularExpression(@"^[0-9+]{9,15}$", ErrorMessage = "Số điện thoại từ 9–15 chữ số")]
    public string SoDienThoai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu")]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public bool AgreeTerms { get; set; } = true;
}

public class CartItemVm
{
    public int MaSanPham { get; set; }
    public string TenSanPham { get; set; } = string.Empty;
    public string AnhChinh { get; set; } = string.Empty;
    public string? MauSac { get; set; }
    public string? KichThuoc { get; set; }
    public decimal DonGia { get; set; }
    public int SoLuong { get; set; }
    public int TonKhaDung { get; set; }
    public decimal ThanhTien => DonGia * SoLuong;
}

public class CheckoutVm
{
    public List<CartItemVm> Items { get; set; } = new();
    public List<DiaChi> SavedAddresses { get; set; } = new();

    public int? SelectedDiaChiId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận")]
    public string TenNguoiNhan { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
    [RegularExpression(@"^[0-9+]{9,15}$", ErrorMessage = "Số điện thoại từ 9–15 chữ số")]
    public string SdtNguoiNhan { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tỉnh/thành phố")]
    public string TinhThanh { get; set; } = "Đà Nẵng";

    [Required(ErrorMessage = "Vui lòng nhập quận/huyện")]
    public string QuanHuyen { get; set; } = "Hải Châu";

    [Required(ErrorMessage = "Vui lòng nhập phường/xã")]
    public string PhuongXa { get; set; } = "Thạch Thang";

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ cụ thể")]
    public string DiaChiCuThe { get; set; } = string.Empty;

    public bool SaveAddress { get; set; } = true;
    public string ShippingMethod { get; set; } = "STANDARD"; // STANDARD | EXPRESS
    [Required]
    [RegularExpression(@"^(COD|BANK_TRANSFER|E_WALLET|CARD)$", ErrorMessage = "Phương thức thanh toán không hợp lệ")]
    public string PaymentMethod { get; set; } = "COD"; // COD | CARD | E_WALLET | BANK_TRANSFER
    public string? PromoCode { get; set; }
    public string? GhiChu { get; set; }

    public decimal TamTinh => Items.Sum(x => x.ThanhTien);
    public decimal PhiVanChuyen => ShippingMethod == "EXPRESS" ? 40000m : 0m;
    public decimal TienGiam { get; set; }
    public decimal TongTien => Math.Max(0, TamTinh - TienGiam + PhiVanChuyen);
}

public class CustomerOrdersVm
{
    public NguoiDung User { get; set; } = null!;
    public List<DonHang> Orders { get; set; } = new();
    public string StatusFilter { get; set; } = "all";
    public string? Search { get; set; }
    public Dictionary<string, int> Counts { get; set; } = new();
}

public class CustomerProfileVm
{
    public NguoiDung User { get; set; } = null!;
    public KhachHang Profile { get; set; } = null!;
    public List<DiaChi> Addresses { get; set; } = new();
    public List<ProductCardVm> WishlistProducts { get; set; } = new();
    public List<DanhGia> MyReviews { get; set; } = new();
    public string ActiveTab { get; set; } = "profile";
}

public class AdminDashboardVm
{
    public int TotalOrders { get; set; }
    public decimal TotalRevenue { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public int PendingOrdersCount { get; set; }
    public List<DonHang> RecentOrders { get; set; } = new();
    public List<TopProductVm> TopProducts { get; set; } = new();
    public List<LowStockVm> LowStocks { get; set; } = new();
    public Dictionary<string, int> StatusDistribution { get; set; } = new();
    public List<RevenuePointVm> RevenueSeries { get; set; } = new();
    public List<CategoryRevenueVm> CategoryRevenues { get; set; } = new();
}

public class TopProductVm
{
    public int MaSanPham { get; set; }
    public string TenSanPham { get; set; } = string.Empty;
    public string TenDanhMuc { get; set; } = string.Empty;
    public string AnhChinh { get; set; } = string.Empty;
    public int SoLuongBan { get; set; }
    public decimal DoanhThu { get; set; }
}

public class LowStockVm
{
    public int MaSanPham { get; set; }
    public string MaSKU { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public string AnhChinh { get; set; } = string.Empty;
    public int SoLuongKhaDung { get; set; }
    public int MucTonToiThieu { get; set; }
}

public class RevenuePointVm
{
    public string Label { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
}

public class CategoryRevenueVm
{
    public string TenDanhMuc { get; set; } = string.Empty;
    public decimal DoanhThu { get; set; }
    public int Percentage { get; set; }
}

public class WarehouseDashboardVm
{
    public List<DonHang> OrdersToPrepare { get; set; } = new();
    public List<TonKho> InventoryItems { get; set; } = new();
    public List<PhieuNhapKho> Receipts { get; set; } = new();
    public List<PhieuXuatKho> Issues { get; set; } = new();
    public List<NhaCungCap> Suppliers { get; set; } = new();
    public List<SanPham> Products { get; set; } = new();
    public NhanVienKho? StaffProfile { get; set; }
}

public class DeliveryDashboardVm
{
    public NhanVienGiaoHang? ShipperProfile { get; set; }
    public List<GiaoHang> ActiveDeliveries { get; set; } = new();
    public List<GiaoHang> CompletedDeliveries { get; set; } = new();
    public decimal TotalCodCollected { get; set; }
    public decimal PendingCodToCollect { get; set; }
}
