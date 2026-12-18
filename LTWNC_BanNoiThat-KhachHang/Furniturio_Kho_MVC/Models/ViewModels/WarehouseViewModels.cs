using System.ComponentModel.DataAnnotations;
using Furniturio_Kho_MVC.Models.Entities;

namespace Furniturio_Kho_MVC.Models.ViewModels;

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

public class WarehouseDashboardVm
{
    public NhanVienKho? StaffProfile { get; set; }
    public string DisplayName { get; set; } = "Nhân viên kho";
    public string WarehouseName { get; set; } = "Kho trung tâm";
    public int TotalSkuCount { get; set; }
    public int TotalUnitCount { get; set; }
    public int PendingOrderCount { get; set; }
    public int LowStockCount { get; set; }
    public int DefectPendingCount { get; set; }
    public List<DonHang> RecentOrders { get; set; } = new();
    public List<TonKho> LowStockItems { get; set; } = new();
    public List<LichSuTonKho> RecentHistories { get; set; } = new();
}

public class WarehouseOrdersVm
{
    public List<DonHang> Orders { get; set; } = new();
    public string? Search { get; set; }
    public string StatusFilter { get; set; } = "pending";
    public int CountAllRelevant { get; set; }
    public int CountConfirmed { get; set; }
    public int CountPreparing { get; set; }
    public int CountReadyToShip { get; set; }
}

public class WarehouseOrderDetailVm
{
    public DonHang Order { get; set; } = null!;
    public Dictionary<int, int> AvailableByProduct { get; set; } = new();
    public string WarehouseName { get; set; } = string.Empty;
}

public class WarehouseInventoryVm
{
    public List<TonKho> Items { get; set; } = new();
    public List<DanhMuc> Categories { get; set; } = new();
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string? StockFilter { get; set; }
    public int TotalSku { get; set; }
    public int TotalUnits { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
}

public class WarehouseImportsVm
{
    public List<PhieuNhapKho> Receipts { get; set; } = new();
    public List<NhaCungCap> Suppliers { get; set; } = new();
    public List<SanPham> Products { get; set; } = new();
    public string? StatusFilter { get; set; }
    public int? PreselectedProductId { get; set; }
    public int DraftCount { get; set; }
    public int CompletedCount { get; set; }
}

public class WarehouseImportDetailVm
{
    public PhieuNhapKho Receipt { get; set; } = null!;
    public List<SanPham> Products { get; set; } = new();
}

public class WarehouseExportsVm
{
    public List<PhieuXuatKho> Issues { get; set; } = new();
    public List<DonHang> OrdersAwaitingExport { get; set; } = new();
    public string? Search { get; set; }
    public string? StatusFilter { get; set; }
}

public class WarehouseExportDetailVm
{
    public PhieuXuatKho Issue { get; set; } = null!;
}

public class WarehouseStocktakeVm
{
    public List<TonKho> Items { get; set; } = new();
    public List<DanhMuc> Categories { get; set; } = new();
    public string WarehouseName { get; set; } = string.Empty;
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
}

public class WarehouseDefectRowVm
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

public class WarehouseDefectsVm
{
    public List<WarehouseDefectRowVm> Defects { get; set; } = new();
    public List<TonKho> InventoryItems { get; set; } = new();
    public string? StatusFilter { get; set; }
    public int PendingCount { get; set; }
    public int ResolvedCount { get; set; }
}

public class WarehouseHistoryVm
{
    public List<LichSuTonKho> Records { get; set; } = new();
    public string? Search { get; set; }
    public string? TypeFilter { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int TotalReceiptUnits { get; set; }
    public int TotalIssueUnits { get; set; }
    public int TotalAdjustCount { get; set; }
}

public class WarehouseProfileVm
{
    public int MaNguoiDung { get; set; }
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

    public string MaNhanVien { get; set; } = "—";
    public string ChucVu { get; set; } = "Nhân viên kho";
    public string TenKho { get; set; } = "Kho trung tâm";
    public string DiaChiKho { get; set; } = string.Empty;
    public DateOnly? NgayVaoLam { get; set; }
    public string TenVaiTro { get; set; } = string.Empty;
}
