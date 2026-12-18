using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Website_BánNộiThất.Models.Entities;

[Table("VaiTro")]
public class VaiTro
{
    [Key]
    public int MaVaiTro { get; set; }
    [Required, MaxLength(50)]
    public string TenVaiTro { get; set; } = string.Empty;
    [MaxLength(200)]
    public string? MoTa { get; set; }

    public ICollection<NguoiDung> NguoiDungs { get; set; } = new List<NguoiDung>();
}

[Table("NguoiDung")]
public class NguoiDung
{
    [Key]
    public int MaNguoiDung { get; set; }
    public int MaVaiTro { get; set; }
    [Required, MaxLength(150)]
    public string Email { get; set; } = string.Empty;
    [Required, MaxLength(255)]
    public string MatKhauMaHoa { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string HoTen { get; set; } = string.Empty;
    [Required, MaxLength(15)]
    public string SoDienThoai { get; set; } = string.Empty;
    [MaxLength(500)]
    public string? AnhDaiDien { get; set; }
    public byte TrangThai { get; set; } = 1;
    public DateTime NgayTao { get; set; } = DateTime.Now;
    public DateTime? NgayCapNhat { get; set; }
    public DateTime? LanDangNhapCuoi { get; set; }

    [ForeignKey(nameof(MaVaiTro))]
    public VaiTro? VaiTro { get; set; }
    public KhachHang? KhachHang { get; set; }
    public NhanVienGiaoHang? NhanVienGiaoHang { get; set; }
    public NhanVienKho? NhanVienKho { get; set; }
}

[Table("KhachHang")]
public class KhachHang
{
    [Key]
    public int MaNguoiDung { get; set; }
    public DateOnly? NgaySinh { get; set; }
    [MaxLength(1)]
    public string? GioiTinh { get; set; }
    public int DiemTichLuy { get; set; } = 0;

    [ForeignKey(nameof(MaNguoiDung))]
    public NguoiDung? NguoiDung { get; set; }
    public ICollection<DiaChi> DiaChis { get; set; } = new List<DiaChi>();
    public GioHang? GioHang { get; set; }
}

[Table("NhanVienGiaoHang")]
public class NhanVienGiaoHang
{
    [Key]
    public int MaNguoiDung { get; set; }
    [Required, MaxLength(20)]
    public string MaNhanVien { get; set; } = string.Empty;
    [MaxLength(50)]
    public string? LoaiXe { get; set; }
    [MaxLength(20)]
    public string? BienSoXe { get; set; }
    public DateOnly NgayVaoLam { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public byte TrangThaiLamViec { get; set; } = 1;

    [ForeignKey(nameof(MaNguoiDung))]
    public NguoiDung? NguoiDung { get; set; }
}

[Table("NhanVienKho")]
public class NhanVienKho
{
    [Key]
    public int MaNguoiDung { get; set; }
    [Required, MaxLength(20)]
    public string MaNhanVien { get; set; } = string.Empty;
    public int MaKho { get; set; }
    [MaxLength(50)]
    public string? ChucVu { get; set; }
    public DateOnly NgayVaoLam { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [ForeignKey(nameof(MaNguoiDung))]
    public NguoiDung? NguoiDung { get; set; }
    [ForeignKey(nameof(MaKho))]
    public Kho? Kho { get; set; }
}

[Table("DiaChi")]
public class DiaChi
{
    [Key]
    public int MaDiaChi { get; set; }
    public int MaKhachHang { get; set; }
    [Required, MaxLength(100)]
    public string TenNguoiNhan { get; set; } = string.Empty;
    [Required, MaxLength(15)]
    public string SdtNguoiNhan { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string TinhThanh { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string QuanHuyen { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string PhuongXa { get; set; } = string.Empty;
    [Required, MaxLength(200)]
    public string DiaChiCuThe { get; set; } = string.Empty;
    public bool LaMacDinh { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.Now;

    [ForeignKey(nameof(MaKhachHang))]
    public KhachHang? KhachHang { get; set; }
}

[Table("ThongBao")]
public class ThongBao
{
    [Key]
    public long MaThongBao { get; set; }
    public int MaNguoiDung { get; set; }
    [Required, MaxLength(200)]
    public string TieuDe { get; set; } = string.Empty;
    [MaxLength(1000)]
    public string? NoiDung { get; set; }
    public bool DaDoc { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.Now;

    [ForeignKey(nameof(MaNguoiDung))]
    public NguoiDung? NguoiDung { get; set; }
}

[Table("DanhMuc")]
public class DanhMuc
{
    [Key]
    public int MaDanhMuc { get; set; }
    public int? MaDanhMucCha { get; set; }
    [Required, MaxLength(100)]
    public string TenDanhMuc { get; set; } = string.Empty;
    [Required, MaxLength(150)]
    public string DuongDan { get; set; } = string.Empty;
    [MaxLength(500)]
    public string? MoTa { get; set; }
    [MaxLength(500)]
    public string? DuongDanAnh { get; set; }
    public int ThuTuHienThi { get; set; }
    public bool HoatDong { get; set; } = true;

    [ForeignKey(nameof(MaDanhMucCha))]
    public DanhMuc? DanhMucCha { get; set; }
    public ICollection<DanhMuc> DanhMucCons { get; set; } = new List<DanhMuc>();
    public ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
}

[Table("NhaCungCap")]
public class NhaCungCap
{
    [Key]
    public int MaNhaCungCap { get; set; }
    [Required, MaxLength(150)]
    public string TenNhaCungCap { get; set; } = string.Empty;
    [MaxLength(100)]
    public string? NguoiLienHe { get; set; }
    [MaxLength(15)]
    public string? SoDienThoai { get; set; }
    [MaxLength(150)]
    public string? Email { get; set; }
    [MaxLength(300)]
    public string? DiaChi { get; set; }
    public bool HoatDong { get; set; } = true;
}

[Table("SanPham")]
public class SanPham
{
    [Key]
    public int MaSanPham { get; set; }
    public int MaDanhMuc { get; set; }
    public int? MaNhaCungCap { get; set; }
    [Required, MaxLength(50)]
    public string MaSKU { get; set; } = string.Empty;
    [Required, MaxLength(200)]
    public string TenSanPham { get; set; } = string.Empty;
    [Required, MaxLength(250)]
    public string DuongDan { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    [MaxLength(100)]
    public string? ChatLieu { get; set; }
    [MaxLength(50)]
    public string? MauSac { get; set; }
    [Column(TypeName = "decimal(8,2)")]
    public decimal? ChieuDaiCm { get; set; }
    [Column(TypeName = "decimal(8,2)")]
    public decimal? ChieuRongCm { get; set; }
    [Column(TypeName = "decimal(8,2)")]
    public decimal? ChieuCaoCm { get; set; }
    [Column(TypeName = "decimal(8,2)")]
    public decimal? CanNangKg { get; set; }
    public int BaoHanhThang { get; set; } = 12;
    [Column(TypeName = "decimal(18,2)")]
    public decimal GiaNhap { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal GiaBan { get; set; }
    [Column(TypeName = "decimal(5,2)")]
    public decimal PhanTramGiam { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal GiaBanCuoi { get; internal set; }
    public byte TrangThai { get; set; } = 1;
    public DateTime NgayTao { get; set; } = DateTime.Now;
    public DateTime? NgayCapNhat { get; set; }

    [ForeignKey(nameof(MaDanhMuc))]
    public DanhMuc? DanhMuc { get; set; }
    [ForeignKey(nameof(MaNhaCungCap))]
    public NhaCungCap? NhaCungCap { get; set; }
    public ICollection<HinhAnhSanPham> HinhAnhs { get; set; } = new List<HinhAnhSanPham>();
    public ICollection<DanhGia> DanhGias { get; set; } = new List<DanhGia>();
    public ICollection<TonKho> TonKhos { get; set; } = new List<TonKho>();
}

[Table("HinhAnhSanPham")]
public class HinhAnhSanPham
{
    [Key]
    public int MaHinhAnh { get; set; }
    public int MaSanPham { get; set; }
    [Required, MaxLength(500)]
    public string DuongDanAnh { get; set; } = string.Empty;
    public bool LaAnhChinh { get; set; }
    public int ThuTuHienThi { get; set; }

    [ForeignKey(nameof(MaSanPham))]
    public SanPham? SanPham { get; set; }
}

[Table("DanhGia")]
public class DanhGia
{
    [Key]
    public int MaDanhGia { get; set; }
    public int MaSanPham { get; set; }
    public int MaKhachHang { get; set; }
    public byte SoSao { get; set; }
    [MaxLength(1000)]
    public string? BinhLuan { get; set; }
    public bool HienThi { get; set; } = true;
    public DateTime NgayTao { get; set; } = DateTime.Now;

    [ForeignKey(nameof(MaSanPham))]
    public SanPham? SanPham { get; set; }
    [ForeignKey(nameof(MaKhachHang))]
    public KhachHang? KhachHang { get; set; }
}

[Table("GioHang")]
public class GioHang
{
    [Key]
    public int MaGioHang { get; set; }
    public int MaKhachHang { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.Now;
    public DateTime? NgayCapNhat { get; set; }

    [ForeignKey(nameof(MaKhachHang))]
    public KhachHang? KhachHang { get; set; }
    public ICollection<ChiTietGioHang> ChiTiets { get; set; } = new List<ChiTietGioHang>();
}

[Table("ChiTietGioHang")]
public class ChiTietGioHang
{
    [Key]
    public int MaChiTietGioHang { get; set; }
    public int MaGioHang { get; set; }
    public int MaSanPham { get; set; }
    public int SoLuong { get; set; } = 1;
    public DateTime NgayThem { get; set; } = DateTime.Now;

    [ForeignKey(nameof(MaGioHang))]
    public GioHang? GioHang { get; set; }
    [ForeignKey(nameof(MaSanPham))]
    public SanPham? SanPham { get; set; }
}

[Table("KhuyenMai")]
public class KhuyenMai
{
    [Key]
    public int MaKhuyenMai { get; set; }
    [Required, MaxLength(30)]
    public string MaCode { get; set; } = string.Empty;
    [MaxLength(300)]
    public string? MoTa { get; set; }
    [Required, MaxLength(10)]
    public string LoaiGiam { get; set; } = "PERCENT";
    [Column(TypeName = "decimal(18,2)")]
    public decimal GiaTriGiam { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal? GiamToiDa { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal DonToiThieu { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public int? GioiHanSuDung { get; set; }
    public int DaSuDung { get; set; }
    public bool HoatDong { get; set; } = true;
}

[Table("DonHang")]
public class DonHang
{
    [Key]
    public int MaDonHang { get; set; }
    [Required, MaxLength(20)]
    public string SoDonHang { get; set; } = string.Empty;
    public int MaKhachHang { get; set; }
    public int? MaKhuyenMai { get; set; }
    [Required, MaxLength(100)]
    public string TenNguoiNhan { get; set; } = string.Empty;
    [Required, MaxLength(15)]
    public string SdtNguoiNhan { get; set; } = string.Empty;
    [Required, MaxLength(500)]
    public string DiaChiGiaoHang { get; set; } = string.Empty;
    [Column(TypeName = "decimal(18,2)")]
    public decimal TamTinh { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal TienGiam { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal PhiVanChuyen { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal TongTien { get; set; }
    [Required, MaxLength(20)]
    public string PhuongThucThanhToan { get; set; } = "COD";
    public byte TrangThaiThanhToan { get; set; }
    public byte TrangThaiDon { get; set; }
    [MaxLength(500)]
    public string? GhiChu { get; set; }
    [MaxLength(500)]
    public string? LyDoHuy { get; set; }
    public int? NguoiXacNhan { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.Now;
    public DateTime? NgayCapNhat { get; set; }

    [ForeignKey(nameof(MaKhachHang))]
    public KhachHang? KhachHang { get; set; }
    [ForeignKey(nameof(MaKhuyenMai))]
    public KhuyenMai? KhuyenMai { get; set; }
    [ForeignKey(nameof(NguoiXacNhan))]
    public NguoiDung? NguoiXacNhanNavigation { get; set; }
    public ICollection<ChiTietDonHang> ChiTiets { get; set; } = new List<ChiTietDonHang>();
    public ICollection<LichSuTrangThaiDonHang> LichSuTrangThais { get; set; } = new List<LichSuTrangThaiDonHang>();
    public ICollection<ThanhToan> ThanhToans { get; set; } = new List<ThanhToan>();
    public GiaoHang? GiaoHang { get; set; }
    public PhieuXuatKho? PhieuXuatKho { get; set; }
}

[Table("ChiTietDonHang")]
public class ChiTietDonHang
{
    [Key]
    public int MaChiTietDon { get; set; }
    public int MaDonHang { get; set; }
    public int MaSanPham { get; set; }
    [Required, MaxLength(200)]
    public string TenSanPham { get; set; } = string.Empty;
    public int SoLuong { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal DonGia { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal ThanhTien { get; internal set; }

    [ForeignKey(nameof(MaDonHang))]
    public DonHang? DonHang { get; set; }
    [ForeignKey(nameof(MaSanPham))]
    public SanPham? SanPham { get; set; }
}

[Table("LichSuTrangThaiDonHang")]
public class LichSuTrangThaiDonHang
{
    [Key]
    public long MaLichSu { get; set; }
    public int MaDonHang { get; set; }
    public byte? TrangThaiCu { get; set; }
    public byte TrangThaiMoi { get; set; }
    public int? NguoiThayDoi { get; set; }
    [MaxLength(500)]
    public string? GhiChu { get; set; }
    public DateTime NgayThayDoi { get; set; } = DateTime.Now;

    [ForeignKey(nameof(MaDonHang))]
    public DonHang? DonHang { get; set; }
    [ForeignKey(nameof(NguoiThayDoi))]
    public NguoiDung? NguoiThayDoiNavigation { get; set; }
}

[Table("ThanhToan")]
public class ThanhToan
{
    [Key]
    public int MaThanhToan { get; set; }
    public int MaDonHang { get; set; }
    [Required, MaxLength(20)]
    public string PhuongThucThanhToan { get; set; } = "COD";
    [Column(TypeName = "decimal(18,2)")]
    public decimal SoTien { get; set; }
    public byte TrangThai { get; set; }
    [MaxLength(100)]
    public string? MaGiaoDich { get; set; }
    public DateTime? NgayThanhToan { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.Now;

    [ForeignKey(nameof(MaDonHang))]
    public DonHang? DonHang { get; set; }
}

[Table("Kho")]
public class Kho
{
    [Key]
    public int MaKho { get; set; }
    [Required, MaxLength(100)]
    public string TenKho { get; set; } = string.Empty;
    [Required, MaxLength(300)]
    public string DiaChi { get; set; } = string.Empty;
    [MaxLength(15)]
    public string? SoDienThoai { get; set; }
    public bool HoatDong { get; set; } = true;
}

[Table("TonKho")]
public class TonKho
{
    public int MaKho { get; set; }
    public int MaSanPham { get; set; }
    public int SoLuongTon { get; set; }
    public int SoLuongGiuCho { get; set; }
    public int SoLuongKhaDung { get; internal set; }
    public int MucTonToiThieu { get; set; } = 5;
    public DateTime NgayCapNhat { get; set; } = DateTime.Now;

    [ForeignKey(nameof(MaKho))]
    public Kho? Kho { get; set; }
    [ForeignKey(nameof(MaSanPham))]
    public SanPham? SanPham { get; set; }
}

[Table("PhieuNhapKho")]
public class PhieuNhapKho
{
    [Key]
    public int MaPhieuNhap { get; set; }
    [Required, MaxLength(20)]
    public string SoPhieuNhap { get; set; } = string.Empty;
    public int MaNhaCungCap { get; set; }
    public int MaKho { get; set; }
    public int NguoiTao { get; set; }
    public byte TrangThai { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal TongTien { get; set; }
    [MaxLength(500)]
    public string? GhiChu { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.Now;
    public DateTime? NgayHoanTat { get; set; }

    [ForeignKey(nameof(MaNhaCungCap))]
    public NhaCungCap? NhaCungCap { get; set; }
    [ForeignKey(nameof(MaKho))]
    public Kho? Kho { get; set; }
    [ForeignKey(nameof(NguoiTao))]
    public NhanVienKho? NguoiTaoNavigation { get; set; }
    public ICollection<ChiTietPhieuNhap> ChiTiets { get; set; } = new List<ChiTietPhieuNhap>();
}

[Table("ChiTietPhieuNhap")]
public class ChiTietPhieuNhap
{
    [Key]
    public int MaChiTiet { get; set; }
    public int MaPhieuNhap { get; set; }
    public int MaSanPham { get; set; }
    public int SoLuong { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal DonGiaNhap { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal ThanhTien { get; internal set; }

    [ForeignKey(nameof(MaPhieuNhap))]
    public PhieuNhapKho? PhieuNhap { get; set; }
    [ForeignKey(nameof(MaSanPham))]
    public SanPham? SanPham { get; set; }
}

[Table("PhieuXuatKho")]
public class PhieuXuatKho
{
    [Key]
    public int MaPhieuXuat { get; set; }
    [Required, MaxLength(20)]
    public string SoPhieuXuat { get; set; } = string.Empty;
    public int MaDonHang { get; set; }
    public int MaKho { get; set; }
    public int NguoiTao { get; set; }
    public byte TrangThai { get; set; }
    [MaxLength(500)]
    public string? GhiChu { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.Now;
    public DateTime? NgayXuat { get; set; }

    [ForeignKey(nameof(MaDonHang))]
    public DonHang? DonHang { get; set; }
    [ForeignKey(nameof(MaKho))]
    public Kho? Kho { get; set; }
    [ForeignKey(nameof(NguoiTao))]
    public NhanVienKho? NguoiTaoNavigation { get; set; }
    public ICollection<ChiTietPhieuXuat> ChiTiets { get; set; } = new List<ChiTietPhieuXuat>();
}

[Table("ChiTietPhieuXuat")]
public class ChiTietPhieuXuat
{
    [Key]
    public int MaChiTiet { get; set; }
    public int MaPhieuXuat { get; set; }
    public int MaSanPham { get; set; }
    public int SoLuong { get; set; }

    [ForeignKey(nameof(MaPhieuXuat))]
    public PhieuXuatKho? PhieuXuat { get; set; }
    [ForeignKey(nameof(MaSanPham))]
    public SanPham? SanPham { get; set; }
}

[Table("LichSuTonKho")]
public class LichSuTonKho
{
    [Key]
    public long MaGiaoDichKho { get; set; }
    public int MaKho { get; set; }
    public int MaSanPham { get; set; }
    [Required, MaxLength(20)]
    public string LoaiGiaoDich { get; set; } = "ADJUST";
    public int SoLuongThayDoi { get; set; }
    [MaxLength(30)]
    public string? LoaiThamChieu { get; set; }
    public int? MaThamChieu { get; set; }
    public int? NguoiTao { get; set; }
    [MaxLength(300)]
    public string? GhiChu { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.Now;

    [ForeignKey(nameof(MaKho))]
    public Kho? Kho { get; set; }
    [ForeignKey(nameof(MaSanPham))]
    public SanPham? SanPham { get; set; }
    [ForeignKey(nameof(NguoiTao))]
    public NguoiDung? NguoiTaoNavigation { get; set; }
}

[Table("GiaoHang")]
public class GiaoHang
{
    [Key]
    public int MaGiaoHang { get; set; }
    public int MaDonHang { get; set; }
    public int? MaNhanVienGiao { get; set; }
    public int? NguoiPhanCong { get; set; }
    public byte TrangThai { get; set; }
    public DateOnly? NgayGiaoDuKien { get; set; }
    public DateTime? NgayPhanCong { get; set; }
    public DateTime? NgayLayHang { get; set; }
    public DateTime? NgayGiaoXong { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal TienThuHo { get; set; }
    public bool DaThuHo { get; set; }
    [MaxLength(500)]
    public string? LyDoThatBai { get; set; }
    [MaxLength(500)]
    public string? AnhXacNhan { get; set; }
    [MaxLength(500)]
    public string? GhiChu { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.Now;

    [ForeignKey(nameof(MaDonHang))]
    public DonHang? DonHang { get; set; }
    [ForeignKey(nameof(MaNhanVienGiao))]
    public NhanVienGiaoHang? NhanVienGiao { get; set; }
    [ForeignKey(nameof(NguoiPhanCong))]
    public NguoiDung? NguoiPhanCongNavigation { get; set; }
    public ICollection<NhatKyGiaoHang> NhatKys { get; set; } = new List<NhatKyGiaoHang>();
}

[Table("NhatKyGiaoHang")]
public class NhatKyGiaoHang
{
    [Key]
    public long MaNhatKy { get; set; }
    public int MaGiaoHang { get; set; }
    public byte TrangThai { get; set; }
    [MaxLength(500)]
    public string? GhiChu { get; set; }
    public int? NguoiTao { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.Now;

    [ForeignKey(nameof(MaGiaoHang))]
    public GiaoHang? GiaoHang { get; set; }
}
