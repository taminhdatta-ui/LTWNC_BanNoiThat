using System.ComponentModel.DataAnnotations;

namespace Website_BánNộiThất.Models.Api.Admin;

public class AdminDashboardDto
{
    public int TongSanPham { get; set; }
    public int TongDonHang { get; set; }
    public int TongNguoiDung { get; set; }
    public int SoMatHangSapHet { get; set; }
    public decimal TongGiaTriDonHang { get; set; }
    public decimal DoanhThuHoanThanh { get; set; }
    public int DonChoXacNhan { get; set; }
    public List<AdminRecentOrderDto> DonHangGanDay { get; set; } = new();
}

public class AdminRecentOrderDto
{
    public int MaDonHang { get; set; }
    public string SoDonHang { get; set; } = string.Empty;
    public string TenNguoiNhan { get; set; } = string.Empty;
    public decimal TongTien { get; set; }
    public byte TrangThaiDon { get; set; }
    public DateTime NgayTao { get; set; }
}

public class AdminProductDto
{
    public int MaSanPham { get; set; }
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
    public int? MaNhaCungCap { get; set; }
    public string? TenNhaCungCap { get; set; }
    public string MaSku { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public string DuongDan { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? ChatLieu { get; set; }
    public string? MauSac { get; set; }
    public decimal? ChieuDaiCm { get; set; }
    public decimal? ChieuRongCm { get; set; }
    public decimal? ChieuCaoCm { get; set; }
    public decimal? CanNangKg { get; set; }
    public int BaoHanhThang { get; set; }
    public decimal GiaNhap { get; set; }
    public decimal GiaBan { get; set; }
    public decimal PhanTramGiam { get; set; }
    public decimal GiaBanCuoi { get; set; }
    public byte TrangThai { get; set; }
    public string AnhChinh { get; set; } = string.Empty;
}

public class AdminUpsertProductRequest
{
    [Range(1, int.MaxValue)]
    public int MaDanhMuc { get; set; }
    public int? MaNhaCungCap { get; set; }

    [Required, MaxLength(50)]
    public string MaSku { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string TenSanPham { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? DuongDan { get; set; }
    public string? MoTa { get; set; }
    [MaxLength(100)]
    public string? ChatLieu { get; set; }
    [MaxLength(50)]
    public string? MauSac { get; set; }
    public decimal? ChieuDaiCm { get; set; }
    public decimal? ChieuRongCm { get; set; }
    public decimal? ChieuCaoCm { get; set; }
    public decimal? CanNangKg { get; set; }
    [Range(0, 120)]
    public int BaoHanhThang { get; set; } = 12;
    [Range(0, double.MaxValue)]
    public decimal GiaNhap { get; set; }
    [Range(1, double.MaxValue)]
    public decimal GiaBan { get; set; }
    [Range(0, 99)]
    public decimal PhanTramGiam { get; set; }
    [Range(0, 2)]
    public byte TrangThai { get; set; } = 1;
}

public class AdminCategoryDto
{
    public int MaDanhMuc { get; set; }
    public int? MaDanhMucCha { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
    public string DuongDan { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? DuongDanAnh { get; set; }
    public int ThuTuHienThi { get; set; }
    public bool HoatDong { get; set; }
    public int SoSanPham { get; set; }
}

public class AdminUpsertCategoryRequest
{
    public int? MaDanhMucCha { get; set; }
    [Required, MaxLength(100)]
    public string TenDanhMuc { get; set; } = string.Empty;
    [MaxLength(150)]
    public string? DuongDan { get; set; }
    [MaxLength(500)]
    public string? MoTa { get; set; }
    [MaxLength(500)]
    public string? DuongDanAnh { get; set; }
    public int ThuTuHienThi { get; set; }
    public bool HoatDong { get; set; } = true;
}

public class AdminSupplierDto
{
    public int MaNhaCungCap { get; set; }
    public string TenNhaCungCap { get; set; } = string.Empty;
    public string? NguoiLienHe { get; set; }
    public string? SoDienThoai { get; set; }
    public string? Email { get; set; }
    public string? DiaChi { get; set; }
    public bool HoatDong { get; set; }
}

public class AdminUpsertSupplierRequest
{
    [Required, MaxLength(150)]
    public string TenNhaCungCap { get; set; } = string.Empty;
    [MaxLength(100)]
    public string? NguoiLienHe { get; set; }
    [MaxLength(15)]
    public string? SoDienThoai { get; set; }
    [EmailAddress, MaxLength(150)]
    public string? Email { get; set; }
    [MaxLength(300)]
    public string? DiaChi { get; set; }
    public bool HoatDong { get; set; } = true;
}

public class AdminUserDto
{
    public int MaNguoiDung { get; set; }
    public int MaVaiTro { get; set; }
    public string TenVaiTro { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public byte TrangThai { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? LanDangNhapCuoi { get; set; }
}

public class AdminUpdateUserRequest
{
    [Required, MaxLength(100)]
    public string HoTen { get; set; } = string.Empty;
    [Required, RegularExpression(@"^[0-9+]{9,15}$")]
    public string SoDienThoai { get; set; } = string.Empty;
    [Range(1, int.MaxValue)]
    public int MaVaiTro { get; set; }
    [Range(0, 1)]
    public byte TrangThai { get; set; } = 1;
}

public class AdminPromotionDto
{
    public int MaKhuyenMai { get; set; }
    public string MaCode { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string LoaiGiam { get; set; } = "PERCENT";
    public decimal GiaTriGiam { get; set; }
    public decimal? GiamToiDa { get; set; }
    public decimal DonToiThieu { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public int? GioiHanSuDung { get; set; }
    public int DaSuDung { get; set; }
    public bool HoatDong { get; set; }
}

public class AdminUpsertPromotionRequest
{
    [Required, MaxLength(30)]
    public string MaCode { get; set; } = string.Empty;
    [MaxLength(300)]
    public string? MoTa { get; set; }
    [Required, RegularExpression(@"^(PERCENT|FIXED)$")]
    public string LoaiGiam { get; set; } = "PERCENT";
    [Range(0.01, double.MaxValue)]
    public decimal GiaTriGiam { get; set; }
    public decimal? GiamToiDa { get; set; }
    [Range(0, double.MaxValue)]
    public decimal DonToiThieu { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public int? GioiHanSuDung { get; set; }
    public bool HoatDong { get; set; } = true;
}

public class AdminReviewDto
{
    public int MaDanhGia { get; set; }
    public int MaSanPham { get; set; }
    public string TenSanPham { get; set; } = string.Empty;
    public int MaKhachHang { get; set; }
    public string TenKhachHang { get; set; } = string.Empty;
    public byte SoSao { get; set; }
    public string? BinhLuan { get; set; }
    public bool HienThi { get; set; }
    public DateTime NgayTao { get; set; }
}

public class UpdateReviewVisibilityRequest
{
    public bool HienThi { get; set; }
}
