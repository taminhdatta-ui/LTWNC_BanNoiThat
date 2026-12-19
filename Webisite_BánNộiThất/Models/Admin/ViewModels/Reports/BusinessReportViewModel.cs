namespace Website_BánNộiThất.Areas.Admin.ViewModels.Reports;

public class BusinessReportViewModel
{
    // Bộ lọc báo cáo
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string GroupBy { get; set; } = "day";

    // A. Báo cáo tổng quan (toàn hệ thống)
    public int TongSanPham { get; set; }
    public int SanPhamDangBan { get; set; }
    public int TongKhachHang { get; set; }
    public int TongDonHang { get; set; }
    public int DonHangHoanThanh { get; set; }
    public decimal TongDoanhThu { get; set; }
    public List<OrderStatusBreakdownItem> DonHangTheoTrangThai { get; set; } = new();

    // B. Báo cáo doanh thu (lọc theo khoảng thời gian, nhóm theo ngày/tháng/năm)
    public int SoDonHoanThanhTrongKy { get; set; }
    public decimal TongTamTinhTrongKy { get; set; }
    public decimal TongGiamGiaTrongKy { get; set; }
    public decimal TongPhiVanChuyenTrongKy { get; set; }
    public decimal TongDoanhThuTrongKy { get; set; }
    public List<RevenuePeriodItem> DoanhThuTheoKy { get; set; } = new();

    // C. Báo cáo sản phẩm
    public List<ProductSalesReportItem> SanPhamBanChay { get; set; } = new();
    public List<ProductSalesReportItem> SanPhamBanCham { get; set; } = new();
    public List<CategoryProductStatsItem> ThongKeTheoDanhMuc { get; set; } = new();
}

public class OrderStatusBreakdownItem
{
    public byte TrangThai { get; set; }
    public string TenTrangThai { get; set; } = string.Empty;
    public string BadgeClass { get; set; } = "bg-secondary";
    public int SoLuongDon { get; set; }
    public decimal TongGiaTri { get; set; }
}

public class RevenuePeriodItem
{
    public string NhanThoiGian { get; set; } = string.Empty;
    public string NhanNgan { get; set; } = string.Empty;
    public int SoDonHoanThanh { get; set; }
    public decimal TamTinh { get; set; }
    public decimal TongGiamGia { get; set; }
    public decimal PhiVanChuyen { get; set; }
    public decimal DoanhThu { get; set; }
}

public class ProductSalesReportItem
{
    public int MaSanPham { get; set; }
    public string MaSku { get; set; } = string.Empty;
    public string TenSanPham { get; set; } = string.Empty;
    public string TenDanhMuc { get; set; } = string.Empty;
    public decimal GiaBanHienTai { get; set; }
    public int SoDonHang { get; set; }
    public int TongSoLuongBan { get; set; }
    public decimal TongDoanhThu { get; set; }
}

public class CategoryProductStatsItem
{
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
    public int TongSoSanPham { get; set; }
    public int SoSanPhamDangBan { get; set; }
    public int SoSanPhamNgungOrAn { get; set; }
    public int TongSoLuongBan { get; set; }
    public decimal TongDoanhThu { get; set; }
}
