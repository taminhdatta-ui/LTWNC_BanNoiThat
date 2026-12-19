using System.ComponentModel.DataAnnotations;

namespace Website_BánNộiThất.Models.Api.Kho;

public class ApiResultDto
{
    public bool Ok { get; set; }
    public string Message { get; set; } = string.Empty;
    public int? CreatedId { get; set; }
}

public class LoginRequestDto
{
    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    public string Password { get; set; } = string.Empty;
}

public class LoginResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public StaffProfileDto User { get; set; } = new();
}

public class StaffProfileDto
{
    public int MaNguoiDung { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string MaNhanVien { get; set; } = "—";
    public string ChucVu { get; set; } = "Nhân viên kho";
    public int MaKho { get; set; }
    public string TenKho { get; set; } = "Kho Đà Nẵng";
    public string DiaChiKho { get; set; } = string.Empty;
    public DateOnly? NgayVaoLam { get; set; }
    public string TenVaiTro { get; set; } = "NhanVienKho";
}

public class UpdateProfileRequestDto
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
    [MaxLength(100)]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
    [RegularExpression(@"^[0-9+]{9,15}$", ErrorMessage = "Số điện thoại từ 9–15 chữ số")]
    public string SoDienThoai { get; set; } = string.Empty;
}

public class UpdateProfileResponseDto
{
    public string Message { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public StaffProfileDto User { get; set; } = new();
}

public class ChangePasswordRequestDto
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;
    [Required, MinLength(6)]
    public string NewPassword { get; set; } = string.Empty;
    [Required]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

public class SidebarBadgesDto
{
    public int PendingOrderBadge { get; set; }
    public int LowStockBadge { get; set; }
    public int DefectBadge { get; set; }
}

public class CategoryOptionDto
{
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
}

public class SupplierOptionDto
{
    public int MaNhaCungCap { get; set; }
    public string TenNhaCungCap { get; set; } = string.Empty;
}

public class ProductOptionDto
{
    public int MaSanPham { get; set; }
    public string MaSKU { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public decimal GiaNhap { get; set; }
}

public class InventoryItemDto
{
    public int MaKho { get; set; }
    public string TenKho { get; set; } = string.Empty;
    public int MaSanPham { get; set; }
    public int MaDanhMuc { get; set; }
    public string MaSKU { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public string TenDanhMuc { get; set; } = string.Empty;
    public string? ChatLieu { get; set; }
    public string? MauSac { get; set; }
    public string AnhChinh { get; set; } = "/images/products/SF-001.jpg";
    public decimal GiaBanCuoi { get; set; }
    public int SoLuongTon { get; set; }
    public int SoLuongGiuCho { get; set; }
    public int SoLuongKhaDung { get; set; }
    public int MucTonToiThieu { get; set; }
    public DateTime NgayCapNhat { get; set; }
}

public class OrderLineDto
{
    public int MaSanPham { get; set; }
    public string MaSKU { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public string AnhChinh { get; set; } = "/images/products/SF-001.jpg";
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien { get; set; }
}

public class OrderSummaryDto
{
    public int MaDonHang { get; set; }
    public string SoDonHang { get; set; } = string.Empty;
    public DateTime NgayTao { get; set; }
    public string TenNguoiNhan { get; set; } = string.Empty;
    public string SdtNguoiNhan { get; set; } = string.Empty;
    public string DiaChiGiaoHang { get; set; } = string.Empty;
    public decimal TongTien { get; set; }
    public string PhuongThucThanhToan { get; set; } = "COD";
    public byte TrangThaiThanhToan { get; set; }
    public byte TrangThaiDon { get; set; }
    public string? GhiChu { get; set; }
    public int? MaPhieuXuat { get; set; }
    public string? SoPhieuXuat { get; set; }
    public byte? TrangThaiPhieuXuat { get; set; }
    public List<OrderLineDto> ChiTiets { get; set; } = new();
}

public class OrderStatusHistoryDto
{
    public byte TrangThaiMoi { get; set; }
    public string? GhiChu { get; set; }
    public DateTime NgayThayDoi { get; set; }
    public string? NguoiThayDoiTen { get; set; }
}

public class OrderDetailResponseDto
{
    public OrderSummaryDto Order { get; set; } = new();
    public string WarehouseName { get; set; } = string.Empty;
    public Dictionary<int, int> AvailableByProduct { get; set; } = new();
    public List<OrderStatusHistoryDto> StatusHistories { get; set; } = new();
}

public class OrdersListResponseDto
{
    public List<OrderSummaryDto> Orders { get; set; } = new();
    public int CountAllRelevant { get; set; }
    public int CountConfirmed { get; set; }
    public int CountPreparing { get; set; }
    public int CountReadyToShip { get; set; }
}

public class OrderActionRequestDto
{
    public string? GhiChu { get; set; }
}

public class InventoryListResponseDto
{
    public List<InventoryItemDto> Items { get; set; } = new();
    public List<CategoryOptionDto> Categories { get; set; } = new();
    public string WarehouseName { get; set; } = string.Empty;
    public int TotalSku { get; set; }
    public int TotalUnits { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
}

public class AdjustStockRequestDto
{
    public int MaKho { get; set; }
    public int MaSanPham { get; set; }
    public int NewQuantity { get; set; }
    public string? GhiChu { get; set; }
}

public class ImportItemDto
{
    public int MaChiTiet { get; set; }
    public int MaSanPham { get; set; }
    public string MaSKU { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public int SoLuong { get; set; }
    public decimal DonGiaNhap { get; set; }
    public decimal ThanhTien { get; set; }
}

public class ImportReceiptDto
{
    public int MaPhieuNhap { get; set; }
    public string SoPhieuNhap { get; set; } = string.Empty;
    public string TenNhaCungCap { get; set; } = string.Empty;
    public string TenKho { get; set; } = string.Empty;
    public string NguoiTaoTen { get; set; } = "Nhân viên kho";
    public byte TrangThai { get; set; }
    public decimal TongTien { get; set; }
    public string? GhiChu { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? NgayHoanTat { get; set; }
    public List<ImportItemDto> ChiTiets { get; set; } = new();
}

public class ImportsListResponseDto
{
    public List<ImportReceiptDto> Receipts { get; set; } = new();
    public List<SupplierOptionDto> Suppliers { get; set; } = new();
    public List<ProductOptionDto> Products { get; set; } = new();
    public int DraftCount { get; set; }
    public int CompletedCount { get; set; }
}

public class ImportDetailResponseDto
{
    public ImportReceiptDto Receipt { get; set; } = new();
    public List<ProductOptionDto> Products { get; set; } = new();
}

public class CreateImportRequestDto
{
    public int MaNhaCungCap { get; set; }
    public int MaSanPham { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGiaNhap { get; set; }
    public string? GhiChu { get; set; }
    public bool CompleteNow { get; set; } = true;
}

public class AddImportItemRequestDto
{
    public int MaSanPham { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGiaNhap { get; set; }
}

public class ExportItemDto
{
    public int MaSanPham { get; set; }
    public string MaSKU { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public int SoLuong { get; set; }
}

public class ExportSlipDto
{
    public int MaPhieuXuat { get; set; }
    public string SoPhieuXuat { get; set; } = string.Empty;
    public int MaDonHang { get; set; }
    public string SoDonHang { get; set; } = string.Empty;
    public string TenNguoiNhan { get; set; } = string.Empty;
    public string SdtNguoiNhan { get; set; } = string.Empty;
    public string DiaChiGiaoHang { get; set; } = string.Empty;
    public string TenKho { get; set; } = string.Empty;
    public string NguoiTaoTen { get; set; } = "Nhân viên kho";
    public byte TrangThai { get; set; }
    public string? GhiChu { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? NgayXuat { get; set; }
    public List<ExportItemDto> ChiTiets { get; set; } = new();
}

public class ExportsListResponseDto
{
    public List<ExportSlipDto> Issues { get; set; } = new();
    public List<OrderSummaryDto> OrdersAwaitingExport { get; set; } = new();
}

public class StockHistoryDto
{
    public long MaGiaoDichKho { get; set; }
    public int MaKho { get; set; }
    public string TenKho { get; set; } = string.Empty;
    public int MaSanPham { get; set; }
    public string MaSKU { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public string LoaiGiaoDich { get; set; } = string.Empty;
    public int SoLuongThayDoi { get; set; }
    public string? LoaiThamChieu { get; set; }
    public string? NguoiTaoTen { get; set; }
    public string? GhiChu { get; set; }
    public DateTime NgayTao { get; set; }
}

public class HistoryListResponseDto
{
    public List<StockHistoryDto> Records { get; set; } = new();
    public int TotalReceiptUnits { get; set; }
    public int TotalIssueUnits { get; set; }
    public int TotalAdjustCount { get; set; }
}

public class DefectRowDto
{
    public long MaGiaoDichKho { get; set; }
    public string Code { get; set; } = string.Empty;
    public int MaKho { get; set; }
    public int MaSanPham { get; set; }
    public string MaSKU { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public string AnhChinh { get; set; } = "/images/products/SF-001.jpg";
    public int SoLuong { get; set; }
    public string LyDo { get; set; } = string.Empty;
    public string HuongXuLy { get; set; } = string.Empty;
    public string TrangThai { get; set; } = "Chờ xử lý";
    public bool DaHoanTat { get; set; }
    public string? NguoiTaoTen { get; set; }
    public DateTime NgayTao { get; set; }
}

public class DefectsListResponseDto
{
    public List<DefectRowDto> Defects { get; set; } = new();
    public List<InventoryItemDto> InventoryItems { get; set; } = new();
    public int PendingCount { get; set; }
    public int ResolvedCount { get; set; }
}

public class ReportDefectRequestDto
{
    public int MaSanPham { get; set; }
    public int SoLuong { get; set; }
    [Required]
    public string LyDo { get; set; } = string.Empty;
    [Required]
    public string HuongXuLy { get; set; } = string.Empty;
    public string? GhiChu { get; set; }
}

public class ResolveDefectRequestDto
{
    public bool NhapLaiKho { get; set; }
}

public class DashboardResponseDto
{
    public string DisplayName { get; set; } = "Nhân viên kho";
    public string WarehouseName { get; set; } = "Kho Đà Nẵng";
    public int TotalSkuCount { get; set; }
    public int TotalUnitCount { get; set; }
    public int PendingOrderCount { get; set; }
    public int LowStockCount { get; set; }
    public int DefectPendingCount { get; set; }
    public List<OrderSummaryDto> RecentOrders { get; set; } = new();
    public List<InventoryItemDto> LowStockItems { get; set; } = new();
    public List<StockHistoryDto> RecentHistories { get; set; } = new();
}
