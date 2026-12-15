
using Admin_BanNoiThat_MVC.Data;
using Admin_BanNoiThat_MVC.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Admin_BanNoiThat_MVC.Controllers;

public class OrdersController : Controller
{
    private readonly QuanLyNoiThatContext _context;

    public OrdersController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    // GET: /Orders
    public async Task<IActionResult> Index(
        string? search,
        string? status,
        string? paymentStatus,
        DateTime? fromDate,
        DateTime? toDate,
        int page = 1)
    {
        const int pageSize = 10;

        var query = _context.DonHangs
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(x =>
                x.SoDonHang.Contains(search) ||
                x.TenNguoiNhan.Contains(search) ||
                x.SdtNguoiNhan.Contains(search));
        }

        if (byte.TryParse(status, out byte orderStatus))
            query = query.Where(x => x.TrangThaiDon == orderStatus);

        if (byte.TryParse(paymentStatus, out byte payStatus))
            query = query.Where(x => x.TrangThaiThanhToan == payStatus);

        if (fromDate.HasValue)
        {
            var start = fromDate.Value.Date;
            query = query.Where(x => x.NgayTao >= start);
        }

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date.AddDays(1);
            query = query.Where(x => x.NgayTao < end);
        }

        int totalItems = await query.CountAsync();
        int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

        page = Math.Max(1, page);
        if (totalPages > 0)
            page = Math.Min(page, totalPages);

        var orders = await query
            .OrderByDescending(x => x.NgayTao)
            .ThenByDescending(x => x.MaDonHang)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.PaymentStatus = paymentStatus;
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalItems = totalItems;

        ViewBag.TotalOrders = await _context.DonHangs.CountAsync();
        ViewBag.TotalRevenue = await _context.DonHangs
            .Where(x => x.TrangThaiThanhToan == 1)
            .SumAsync(x => (decimal?)x.TongTien) ?? 0;

        return View(orders);
    }

    // GET: /Orders/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var order = await _context.DonHangs
            .AsNoTracking()
            .Include(x => x.ChiTietDonHangs)
                .ThenInclude(x => x.MaSanPhamNavigation)
            .Include(x => x.LichSuTrangThaiDonHangs)
                .ThenInclude(x => x.NguoiThayDoiNavigation)
            .Include(x => x.MaKhuyenMaiNavigation)
            .FirstOrDefaultAsync(x => x.MaDonHang == id);

        if (order == null)
            return NotFound();

        return View(order);
    }

    // GET: /Orders/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var order = await _context.DonHangs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaDonHang == id);

        if (order == null)
            return NotFound();

        return View(order);
    }

    // POST: /Orders/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        byte trangThaiDon,
        byte trangThaiThanhToan,
        string? ghiChu)
    {
        var order = await _context.DonHangs
            .FirstOrDefaultAsync(x => x.MaDonHang == id);

        if (order == null)
            return NotFound();

        byte oldStatus = order.TrangThaiDon;

        order.TrangThaiDon = trangThaiDon;
        order.TrangThaiThanhToan = trangThaiThanhToan;
        order.GhiChu = string.IsNullOrWhiteSpace(ghiChu)
            ? null
            : ghiChu.Trim();
        order.NgayCapNhat = DateTime.Now;

        if (oldStatus != trangThaiDon)
        {
            _context.LichSuTrangThaiDonHangs.Add(
                new LichSuTrangThaiDonHang
                {
                    MaDonHang = order.MaDonHang,
                    TrangThaiCu = oldStatus,
                    TrangThaiMoi = trangThaiDon,
                    GhiChu = "Quản trị viên cập nhật trạng thái đơn hàng.",
                    NgayThayDoi = DateTime.Now
                });
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = "Cập nhật đơn hàng thành công.";

        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Orders/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var order = await _context.DonHangs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaDonHang == id);

        if (order == null)
            return NotFound();

        ViewBag.HasDetails = await _context.Set<ChiTietDonHang>()
            .AnyAsync(x => x.MaDonHang == id);

        ViewBag.HasHistory = await _context.Set<LichSuTrangThaiDonHang>()
            .AnyAsync(x => x.MaDonHang == id);

        return View(order);
    }

    // POST: /Orders/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var order = await _context.DonHangs
            .Include(x => x.ChiTietDonHangs)
            .Include(x => x.LichSuTrangThaiDonHangs)
            .Include(x => x.ThanhToans)
            .Include(x => x.GiaoHang)
            .Include(x => x.PhieuXuatKho)
            .FirstOrDefaultAsync(x => x.MaDonHang == id);

        if (order == null)
            return NotFound();

        // Không xóa đơn hàng đã phát sinh dữ liệu giao dịch.
        if (order.ChiTietDonHangs.Any() ||
            order.LichSuTrangThaiDonHangs.Any() ||
            order.ThanhToans.Any() ||
            order.GiaoHang != null ||
            order.PhieuXuatKho != null)
        {
            TempData["Error"] =
                "Không thể xóa đơn hàng đã phát sinh chi tiết, thanh toán, giao hàng, xuất kho hoặc lịch sử trạng thái.";

            return RedirectToAction(nameof(Delete), new { id });
        }

        _context.DonHangs.Remove(order);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Xóa đơn hàng thành công.";

        return RedirectToAction(nameof(Index));
    }
}
