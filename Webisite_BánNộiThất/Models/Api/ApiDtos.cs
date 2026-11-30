using System.ComponentModel.DataAnnotations;

namespace Website_BánNộiThất.Models.Api;

// ---------- Auth ----------
public class ApiLoginRequest
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    public string Password { get; set; } = string.Empty;
}

public class ApiRegisterRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    [MaxLength(100)]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(@"^[0-9+]{9,15}$", ErrorMessage = "Số điện thoại phải từ 9–15 chữ số.")]
    public string SoDienThoai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự.")]
    public string Password { get; set; } = string.Empty;
}

public class AuthTokenResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public DateTime ExpiresAtUtc { get; set; }
    public UserProfileDto User { get; set; } = null!;
}

// ---------- Users ----------
public class UserProfileDto
{
    public int MaNguoiDung { get; set; }
    public string Email { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;
    public string? GioiTinh { get; set; }
    public DateOnly? NgaySinh { get; set; }
    public int? DiemTichLuy { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? LanDangNhapCuoi { get; set; }
}

public class UpdateProfileRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    [MaxLength(100)]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(@"^[0-9+]{9,15}$", ErrorMessage = "Số điện thoại phải từ 9–15 chữ số.")]
    public string SoDienThoai { get; set; } = string.Empty;

    [RegularExpression(@"^(M|F|O)?$", ErrorMessage = "Giới tính chỉ nhận giá trị M, F hoặc O.")]
    public string? GioiTinh { get; set; }

    public DateOnly? NgaySinh { get; set; }
}

// ---------- Categories ----------
public class CategoryDto
{
    public int MaDanhMuc { get; set; }
    public int? MaDanhMucCha { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
    public string DuongDan { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? DuongDanAnh { get; set; }
    public int ThuTuHienThi { get; set; }
    public int SoSanPham { get; set; }
}

// ---------- Products ----------
public class ProductSummaryDto
{
    public int MaSanPham { get; set; }
    public string MaSKU { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public string DuongDan { get; set; } = string.Empty;
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
    public string? ChatLieu { get; set; }
    public string? MauSac { get; set; }
    public decimal GiaBan { get; set; }
    public decimal PhanTramGiam { get; set; }
    public decimal GiaBanCuoi { get; set; }
    public string AnhChinh { get; set; } = string.Empty;
    public string? Model3DUrl { get; set; }
    public double SaoTrungBinh { get; set; }
    public int SoDanhGia { get; set; }
    public int TongKhaDung { get; set; }
}

public class ProductDetailDto : ProductSummaryDto
{
    public string? MoTa { get; set; }
    public decimal? ChieuDaiCm { get; set; }
    public decimal? ChieuRongCm { get; set; }
    public decimal? ChieuCaoCm { get; set; }
    public decimal? CanNangKg { get; set; }
    public int BaoHanhThang { get; set; }
    public List<string> GalleryImages { get; set; } = new();
    public Dictionary<int, int> StarDistribution { get; set; } = new();
}

// ---------- Reviews ----------
public class ReviewDto
{
    public int MaDanhGia { get; set; }
    public int MaSanPham { get; set; }
    public int MaKhachHang { get; set; }
    public string TenKhachHang { get; set; } = string.Empty;
    public byte SoSao { get; set; }
    public string? BinhLuan { get; set; }
    public DateTime NgayTao { get; set; }
}

public class ProductReviewsDto
{
    public int MaSanPham { get; set; }
    public double SaoTrungBinh { get; set; }
    public int SoDanhGia { get; set; }
    public Dictionary<int, int> StarDistribution { get; set; } = new();
    public List<ReviewDto> Reviews { get; set; } = new();
}

public class UpsertReviewRequest
{
    [Range(1, 5, ErrorMessage = "Số sao đánh giá phải từ 1 đến 5.")]
    public byte SoSao { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập nội dung nhận xét.")]
    [MaxLength(1000, ErrorMessage = "Nội dung nhận xét tối đa 1000 ký tự.")]
    public string BinhLuan { get; set; } = string.Empty;
}

// ---------- Cart ----------
public class CartItemDto
{
    public int MaSanPham { get; set; }
    public string MaSKU { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public string AnhChinh { get; set; } = string.Empty;
    public string? MauSac { get; set; }
    public decimal DonGia { get; set; }
    public int SoLuong { get; set; }
    public int TonKhaDung { get; set; }
    public decimal ThanhTien => DonGia * SoLuong;
}

public class CartDto
{
    public List<CartItemDto> Items { get; set; } = new();
    public int TotalQuantity => Items.Sum(i => i.SoLuong);
    public decimal Subtotal => Items.Sum(i => i.ThanhTien);
}

public class AddCartItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Mã sản phẩm không hợp lệ.")]
    public int MaSanPham { get; set; }

    [Range(1, 999, ErrorMessage = "Số lượng phải từ 1 đến 999.")]
    public int SoLuong { get; set; } = 1;
}

public class UpdateCartItemRequest
{
    [Range(0, 999, ErrorMessage = "Số lượng phải từ 0 đến 999 (0 để xóa khỏi giỏ).")]
    public int SoLuong { get; set; }
}

// ---------- Orders ----------
public class CreateOrderRequest
{
    public int? MaDiaChi { get; set; }

    [MaxLength(100)]
    public string? TenNguoiNhan { get; set; }

    [RegularExpression(@"^([0-9+]{9,15})?$", ErrorMessage = "Số điện thoại người nhận không hợp lệ.")]
    public string? SdtNguoiNhan { get; set; }

    [MaxLength(100)]
    public string? TinhThanh { get; set; }

    [MaxLength(100)]
    public string? QuanHuyen { get; set; }

    [MaxLength(100)]
    public string? PhuongXa { get; set; }

    [MaxLength(250)]
    public string? DiaChiCuThe { get; set; }

    [Required]
    [RegularExpression(@"^(COD|BANK_TRANSFER|E_WALLET|CARD)$", ErrorMessage = "Phương thức thanh toán chỉ hỗ trợ COD, BANK_TRANSFER, E_WALLET hoặc CARD.")]
    public string PhuongThucThanhToan { get; set; } = "COD";

    [MaxLength(30)]
    public string? MaCode { get; set; }

    [MaxLength(500)]
    public string? GhiChu { get; set; }
}

public class CancelOrderRequest
{
    [MaxLength(500)]
    public string? LyDoHuy { get; set; }
}

public class UpdateOrderStatusRequest
{
    [Range(0, 7, ErrorMessage = "Trạng thái đơn hàng không hợp lệ (0..7).")]
    public byte TrangThaiMoi { get; set; }

    [MaxLength(500)]
    public string? GhiChu { get; set; }
}

public class OrderItemDto
{
    public int MaSanPham { get; set; }
    public string TenSanPham { get; set; } = string.Empty;
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien { get; set; }
}

public class OrderSummaryDto
{
    public int MaDonHang { get; set; }
    public string SoDonHang { get; set; } = string.Empty;
    public byte TrangThaiDon { get; set; }
    public string TenTrangThaiDon { get; set; } = string.Empty;
    public byte TrangThaiThanhToan { get; set; }
    public string TenTrangThaiThanhToan { get; set; } = string.Empty;
    public string PhuongThucThanhToan { get; set; } = string.Empty;
    public decimal TamTinh { get; set; }
    public decimal TienGiam { get; set; }
    public decimal PhiVanChuyen { get; set; }
    public decimal TongTien { get; set; }
    public DateTime NgayTao { get; set; }
}

public class OrderDetailDto : OrderSummaryDto
{
    public int MaKhachHang { get; set; }
    public string TenNguoiNhan { get; set; } = string.Empty;
    public string SdtNguoiNhan { get; set; } = string.Empty;
    public string DiaChiGiaoHang { get; set; } = string.Empty;
    public string? GhiChu { get; set; }
    public string? LyDoHuy { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
}
