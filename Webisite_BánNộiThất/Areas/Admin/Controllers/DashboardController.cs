using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Areas.Admin.ViewModels;

namespace Website_BánNộiThất.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "QuanTri")]
public class DashboardController : Controller
{
    private readonly QuanLyNoiThatContext _context;

    public DashboardController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? period = "week", string? week = null, string? month = null, int? year = null)
    {
        var viewModel = await BuildDashboardViewModelAsync(period, week, month, year);
        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> ExportReport(string? period = "week", string? week = null, string? month = null, int? year = null)
    {
        var model = await BuildDashboardViewModelAsync(period, week, month, year);

        var sb = new StringBuilder();
        sb.AppendLine($"Bao cao tong quan Furniturio ({model.PeriodLabel})");
        sb.AppendLine($"Ngay xuat,{DateTime.Now:dd/MM/yyyy HH:mm}");
        sb.AppendLine($"Tong don hang,{model.TongDonHang}");
        sb.AppendLine($"Don cho xac nhan,{model.DonChoXacNhan}");
        sb.AppendLine($"Doanh thu don hoan thanh,{model.DoanhThuHoanThanh:0}");
        sb.AppendLine($"Khach hang,{model.TongKhachHang}");
        sb.AppendLine($"San pham,{model.TongSanPham}");
        sb.AppendLine();
        sb.AppendLine("Moc thoi gian,So don hoan thanh,Doanh thu (VND)");
        foreach (var item in model.BieuDoDoanhThu)
        {
            sb.AppendLine($"{item.Nhan},{item.SoDonHang},{item.DoanhThu:0}");
        }

        sb.AppendLine();
        sb.AppendLine("Trang thai don hang,So luong");
        sb.AppendLine($"Hoan thanh,{model.DonHoanThanh}");
        sb.AppendLine($"Dang giao,{model.DonDangGiao}");
        sb.AppendLine($"Cho xu ly,{model.DonChoXuLy}");
        sb.AppendLine($"Da huy,{model.DonDaHuy}");

        var bom = Encoding.UTF8.GetPreamble();
        var csvBytes = Encoding.UTF8.GetBytes(sb.ToString());
        var result = bom.Concat(csvBytes).ToArray();

        return File(result, "text/csv; charset=utf-8", $"bao-cao-tong-quan-{model.Period}-{DateTime.Now:yyyyMMdd}.csv");
    }

    public IActionResult ComingSoon(string? feature)
    {
        ViewBag.FeatureName = string.IsNullOrWhiteSpace(feature)
            ? "Chức năng mở rộng"
            : feature.Trim();

        return View();
    }

    private async Task<DashboardViewModel> BuildDashboardViewModelAsync(
        string? period,
        string? week,
        string? month,
        int? year)
    {
        var homNay = DateTime.Today;
        var normalizedPeriod = period?.Trim().ToLowerInvariant() switch
        {
            "month" => "month",
            "year" => "year",
            _ => "week"
        };

        var currentIsoYear = ISOWeek.GetYear(homNay);
        var currentIsoWeek = ISOWeek.GetWeekOfYear(homNay);
        var defaultWeek = $"{currentIsoYear}-W{currentIsoWeek:00}";
        var defaultMonth = homNay.ToString("yyyy-MM");

        var dbYears = await _context.DonHangs
            .AsNoTracking()
            .Select(x => x.NgayTao.Year)
            .Distinct()
            .ToListAsync();

        var availableYears = dbYears
            .Append(homNay.Year)
            .Distinct()
            .OrderByDescending(y => y)
            .ToList();

        var selectedYear = year.HasValue && year.Value >= 2000 && year.Value <= 2100
            ? year.Value
            : homNay.Year;
        if (!availableYears.Contains(selectedYear))
        {
            availableYears.Add(selectedYear);
            availableYears = availableYears.OrderByDescending(y => y).ToList();
        }

        var selectedMonth = ParseMonthValue(month, homNay, out var monthStart)
            ? month!.Trim()
            : defaultMonth;
        if (selectedMonth == defaultMonth)
            monthStart = new DateTime(homNay.Year, homNay.Month, 1);

        var selectedWeek = ParseWeekValue(week, out var weekStart)
            ? week!.Trim()
            : defaultWeek;
        if (selectedWeek == defaultWeek)
            weekStart = ISOWeek.ToDateTime(currentIsoYear, currentIsoWeek, DayOfWeek.Monday);

        var viewModel = new DashboardViewModel
        {
            Period = normalizedPeriod,
            SelectedWeek = selectedWeek,
            SelectedMonth = selectedMonth,
            SelectedYear = selectedYear,
            AvailableYears = availableYears,
            TongSanPham = await _context.SanPhams.CountAsync(),
            TongDonHang = await _context.DonHangs.CountAsync(),
            DonChoXacNhan = await _context.DonHangs.CountAsync(x => x.TrangThaiDon == 0),
            TongKhachHang = await _context.KhachHangs.CountAsync(),
            SoMatHangSapHet = await _context.TonKhos.CountAsync(x => x.SoLuongTon <= x.MucTonToiThieu),
            DoanhThuHoanThanh = await _context.DonHangs
                .Where(x => x.TrangThaiDon == 5)
                .SumAsync(x => (decimal?)x.TongTien) ?? 0m,
            DonHoanThanh = await _context.DonHangs.CountAsync(x => x.TrangThaiDon == 5),
            DonDangGiao = await _context.DonHangs.CountAsync(x => x.TrangThaiDon == 4),
            DonChoXuLy = await _context.DonHangs.CountAsync(x => x.TrangThaiDon <= 3),
            DonDaHuy = await _context.DonHangs.CountAsync(x => x.TrangThaiDon == 6 || x.TrangThaiDon == 7)
        };

        viewModel.DonHangGanDay = await _context.DonHangs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Take(10)
            .Select(x => new DonHangDashboardViewModel
            {
                MaDonHang = x.MaDonHang,
                SoDonHang = x.SoDonHang,
                TenNguoiNhan = x.TenNguoiNhan,
                TongTien = x.TongTien,
                TrangThaiDon = x.TrangThaiDon,
                NgayTao = x.NgayTao
            })
            .ToListAsync();

        if (normalizedPeriod == "year")
        {
            viewModel.PeriodLabel = $"Năm {selectedYear}";
            var startOfYear = new DateTime(selectedYear, 1, 1);
            var endOfYear = startOfYear.AddYears(1);

            var yearOrders = await _context.DonHangs
                .AsNoTracking()
                .Where(x => x.TrangThaiDon == 5 && x.NgayTao >= startOfYear && x.NgayTao < endOfYear)
                .Select(x => new { x.NgayTao.Month, x.TongTien })
                .ToListAsync();

            viewModel.BieuDoDoanhThu = Enumerable.Range(1, 12)
                .Select(m =>
                {
                    var items = yearOrders.Where(x => x.Month == m).ToList();
                    return new DoanhThuBieuDoViewModel
                    {
                        Nhan = $"T{m}",
                        SoDonHang = items.Count,
                        DoanhThu = items.Sum(x => x.TongTien)
                    };
                })
                .ToList();
        }
        else if (normalizedPeriod == "month")
        {
            viewModel.PeriodLabel = $"Tháng {monthStart:MM/yyyy}";
            var daysInMonth = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);
            var endOfMonth = monthStart.AddMonths(1);

            var monthOrders = await _context.DonHangs
                .AsNoTracking()
                .Where(x => x.TrangThaiDon == 5 && x.NgayTao >= monthStart && x.NgayTao < endOfMonth)
                .Select(x => new { x.NgayTao.Date, x.TongTien })
                .ToListAsync();

            viewModel.BieuDoDoanhThu = Enumerable.Range(0, daysInMonth)
                .Select(offset =>
                {
                    var day = monthStart.AddDays(offset);
                    var items = monthOrders.Where(x => x.Date == day).ToList();
                    return new DoanhThuBieuDoViewModel
                    {
                        Nhan = day.ToString("dd/MM"),
                        SoDonHang = items.Count,
                        DoanhThu = items.Sum(x => x.TongTien)
                    };
                })
                .ToList();
        }
        else
        {
            var isoW = ISOWeek.GetWeekOfYear(weekStart);
            var isoY = ISOWeek.GetYear(weekStart);
            var weekEnd = weekStart.AddDays(6);
            viewModel.PeriodLabel = $"Tuần {isoW}/{isoY} ({weekStart:dd/MM} – {weekEnd:dd/MM/yyyy})";

            var endExclusive = weekStart.AddDays(7);
            var weekOrders = await _context.DonHangs
                .AsNoTracking()
                .Where(x => x.TrangThaiDon == 5 && x.NgayTao >= weekStart && x.NgayTao < endExclusive)
                .Select(x => new { x.NgayTao.Date, x.TongTien })
                .ToListAsync();

            viewModel.BieuDoDoanhThu = Enumerable.Range(0, 7)
                .Select(offset =>
                {
                    var day = weekStart.AddDays(offset);
                    var items = weekOrders.Where(x => x.Date == day).ToList();
                    return new DoanhThuBieuDoViewModel
                    {
                        Nhan = day.ToString("dd/MM"),
                        SoDonHang = items.Count,
                        DoanhThu = items.Sum(x => x.TongTien)
                    };
                })
                .ToList();
        }

        return viewModel;
    }

    private static bool ParseMonthValue(string? value, DateTime fallback, out DateTime monthStart)
    {
        monthStart = new DateTime(fallback.Year, fallback.Month, 1);
        if (string.IsNullOrWhiteSpace(value))
            return false;

        if (DateTime.TryParseExact(value.Trim(), "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            monthStart = new DateTime(parsed.Year, parsed.Month, 1);
            return true;
        }

        return false;
    }

    private static bool ParseWeekValue(string? value, out DateTime weekMonday)
    {
        weekMonday = DateTime.Today;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var parts = value.Trim().Split("-W", StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2
            && int.TryParse(parts[0], out var isoYear)
            && int.TryParse(parts[1], out var isoWeek)
            && isoYear >= 2000 && isoYear <= 2100
            && isoWeek >= 1 && isoWeek <= ISOWeek.GetWeeksInYear(isoYear))
        {
            weekMonday = ISOWeek.ToDateTime(isoYear, isoWeek, DayOfWeek.Monday);
            return true;
        }

        return false;
    }
}
