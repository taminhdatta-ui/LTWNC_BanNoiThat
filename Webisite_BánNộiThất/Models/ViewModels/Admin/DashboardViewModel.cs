namespace Website_BánNộiThất.Areas.Admin.ViewModels;

public class DashboardViewModel
{
    public int TongSanPham { get; set; }
    public int TongDonHang { get; set; }
    public int TongNguoiDung { get; set; }
    public int SoMatHangSapHet { get; set; }

    public decimal TongGiaTriDonHang { get; set; }

    public List<DonHangDashboardViewModel> DonHangGanDay { get; set; } = new();

    public List<ThongKeDonHangViewModel> ThongKe7Ngay { get; set; } = new();
}

public class DonHangDashboardViewModel
{
    public int MaDonHang { get; set; }
    public string SoDonHang { get; set; } = string.Empty;
    public string TenNguoiNhan { get; set; } = string.Empty;
    public decimal TongTien { get; set; }
    public byte TrangThaiDon { get; set; }
    public DateTime NgayTao { get; set; }
}

public class ThongKeDonHangViewModel
{
    public DateTime Ngay { get; set; }
    public int SoDonHang { get; set; }
}