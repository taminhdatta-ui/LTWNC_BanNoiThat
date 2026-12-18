using Microsoft.AspNetCore.Mvc.Rendering;

namespace Website_BánNộiThất.Areas.Admin.ViewModels.Reports;

public class InventoryReportViewModel
{
    // Bộ lọc
    public int? MaKho { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Search { get; set; }
    public List<SelectListItem> DanhSachKho { get; set; } = new();

    // Chỉ số tổng quan tồn kho
    public int TongSoDongTonKho { get; set; }
    public int TongSoLuongTon { get; set; }
    public int TongSoLuongGiuCho { get; set; }
    public int TongSoLuongKhaDung { get; set; }
    public int SoMatHangSapHet { get; set; }
    public int SoMatHangHetHang { get; set; }

    // Chỉ số tổng hợp nhập / xuất trong kỳ
    public int TongPhieuNhap { get; set; }
    public int PhieuNhapHoanTat { get; set; }
    public int TongSoLuongNhap { get; set; }
    public decimal TongGiaTriNhap { get; set; }

    public int TongPhieuXuat { get; set; }
    public int PhieuXuatHoanTat { get; set; }
    public int TongSoLuongXuat { get; set; }

    // Bảng & biểu đồ
    public List<InventoryCategoryStatsItem> TonKhoTheoDanhMuc { get; set; } = new();
    public List<InventoryProductItem> TonKhoTheoSanPham { get; set; } = new();
    public List<InventoryLowStockItem> SanPhamSapHet { get; set; } = new();
    public List<InventoryMovementPeriodItem> BienDongNhapXuatTheoNgay { get; set; } = new();
    public List<InventoryMovementTypeSummary> TongHopTheoLoaiGiaoDich { get; set; } = new();
    public List<InventoryHistoryItem> LichSuNhapXuat { get; set; } = new();
}

public class InventoryCategoryStatsItem
{
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
    public int SoSanPham { get; set; }
    public int TongTon { get; set; }
    public int TongGiuCho { get; set; }
    public int TongKhaDung { get; set; }
    public int SoMatHangSapHet { get; set; }
}

public class InventoryProductItem
{
    public int MaKho { get; set; }
    public string TenKho { get; set; } = string.Empty;
    public int MaSanPham { get; set; }
    public string MaSku { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public string TenDanhMuc { get; set; } = string.Empty;
    public int SoLuongTon { get; set; }
    public int SoLuongGiuCho { get; set; }
    public int SoLuongKhaDung { get; set; }
    public int MucTonToiThieu { get; set; }
    public DateTime NgayCapNhat { get; set; }
}

public class InventoryLowStockItem
{
    public int MaKho { get; set; }
    public string TenKho { get; set; } = string.Empty;
    public int MaSanPham { get; set; }
    public string MaSku { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public int SoLuongTon { get; set; }
    public int SoLuongGiuCho { get; set; }
    public int SoLuongKhaDung { get; set; }
    public int MucTonToiThieu { get; set; }
}

public class InventoryMovementPeriodItem
{
    public DateTime Ngay { get; set; }
    public int SoLuongNhap { get; set; }
    public int SoLuongXuat { get; set; }
}

public class InventoryMovementTypeSummary
{
    public string LoaiGiaoDich { get; set; } = string.Empty;
    public string TenLoaiGiaoDich { get; set; } = string.Empty;
    public int SoLuotGiaoDich { get; set; }
    public int TongThayDoi { get; set; }
}

public class InventoryHistoryItem
{
    public long MaGiaoDichKho { get; set; }
    public string TenKho { get; set; } = string.Empty;
    public int MaSanPham { get; set; }
    public string MaSku { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public string LoaiGiaoDich { get; set; } = string.Empty;
    public string TenLoaiGiaoDich { get; set; } = string.Empty;
    public int SoLuongThayDoi { get; set; }
    public string? LoaiThamChieu { get; set; }
    public int? MaThamChieu { get; set; }
    public string? NguoiThucHien { get; set; }
    public string? GhiChu { get; set; }
    public DateTime NgayTao { get; set; }
}
