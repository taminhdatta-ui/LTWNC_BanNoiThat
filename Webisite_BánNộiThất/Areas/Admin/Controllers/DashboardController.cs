using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

    public async Task<IActionResult> Index()
    {
        var homNay = DateTime.Today;
        var ngayBatDau = homNay.AddDays(-6);

        var viewModel = new DashboardViewModel
        {
            // Tổng số sản phẩm
            TongSanPham = await _context.SanPhams
                .CountAsync(),

            // Tổng số đơn hàng
            TongDonHang = await _context.DonHangs
                .CountAsync(),

            // Tổng số người dùng
            TongNguoiDung = await _context.NguoiDungs
                .CountAsync(),

            // Số mặt hàng có tồn kho <= mức tồn tối thiểu
            SoMatHangSapHet = await _context.TonKhos
                .CountAsync(x => x.SoLuongTon <= x.MucTonToiThieu),

            // Tổng giá trị đơn hàng được ghi nhận trong hệ thống
            TongGiaTriDonHang = await _context.DonHangs
                .SumAsync(x => (decimal?)x.TongTien) ?? 0
        };

        // 10 đơn hàng mới nhất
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

        // Thống kê số đơn hàng trong 7 ngày gần nhất
        var ngayTaoDonHang = await _context.DonHangs
            .AsNoTracking()
            .Where(x => x.NgayTao >= ngayBatDau &&
                        x.NgayTao < homNay.AddDays(1))
            .Select(x => x.NgayTao)
            .ToListAsync();

        viewModel.ThongKe7Ngay = Enumerable.Range(0, 7)
            .Select(i =>
            {
                var ngay = ngayBatDau.AddDays(i);

                return new ThongKeDonHangViewModel
                {
                    Ngay = ngay,
                    SoDonHang = ngayTaoDonHang.Count(x => x.Date == ngay)
                };
            })
            .ToList();

        return View(viewModel);
    }

    public IActionResult ComingSoon(string? feature)
    {
        ViewBag.FeatureName = string.IsNullOrWhiteSpace(feature)
            ? "Chức năng mở rộng"
            : feature.Trim();

        return View();
    }
}