namespace Website_BánNộiThất.Areas.Admin.ViewModels;

public class DashboardViewModel
{
    public string Period { get; set; } = "week";
    public string PeriodLabel { get; set; } = "7 ngày gần nhất";

    public string SelectedWeek { get; set; } = string.Empty;
    public string SelectedMonth { get; set; } = string.Empty;
    public int SelectedYear { get; set; } = DateTime.Today.Year;
    public List<int> AvailableYears { get; set; } = new();

    public int TongSanPham { get; set; }
    public int TongDonHang { get; set; }
    public int DonChoXacNhan { get; set; }
    public int TongKhachHang { get; set; }
    public int SoMatHangSapHet { get; set; }

    public decimal DoanhThuHoanThanh { get; set; }

    public int DonHoanThanh { get; set; }
    public int DonDangGiao { get; set; }
    public int DonChoXuLy { get; set; }
    public int DonDaHuy { get; set; }

    public List<DonHangDashboardViewModel> DonHangGanDay { get; set; } = new();
    public List<DoanhThuBieuDoViewModel> BieuDoDoanhThu { get; set; } = new();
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

public class DoanhThuBieuDoViewModel
{
    public string Nhan { get; set; } = string.Empty;
    public decimal DoanhThu { get; set; }
    public int SoDonHang { get; set; }
}
