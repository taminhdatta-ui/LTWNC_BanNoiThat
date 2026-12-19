using System.Security.Claims;
using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Areas.Admin.Helpers;
using Website_BánNộiThất.Areas.Admin.Models.Entities;
using Website_BánNộiThất.Areas.Admin.ViewModels.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "QuanTri")]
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

        byte? parsedStatus = null;
        if (byte.TryParse(status, out byte orderStatus) && OrderStatusHelper.IsValidOrderStatus(orderStatus))
        {
            parsedStatus = orderStatus;
            query = query.Where(x => x.TrangThaiDon == orderStatus);
        }

        byte? parsedPaymentStatus = null;
        if (byte.TryParse(paymentStatus, out byte payStatus) && OrderStatusHelper.IsValidPaymentStatus(payStatus))
        {
            parsedPaymentStatus = payStatus;
            query = query.Where(x => x.TrangThaiThanhToan == payStatus);
        }

        if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
        {
            TempData["Error"] = "Ngày bắt đầu không được lớn hơn ngày kết thúc.";
            (fromDate, toDate) = (toDate, fromDate);
        }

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
        ViewBag.Status = parsedStatus?.ToString();
        ViewBag.PaymentStatus = parsedPaymentStatus?.ToString();
        ViewBag.OrderStatuses = OrderStatusHelper.GetOrderStatusSelectList(parsedStatus);
        ViewBag.PaymentStatuses = OrderStatusHelper.GetPaymentStatusSelectList(parsedPaymentStatus);
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalItems = totalItems;

        ViewBag.TotalOrders = await _context.DonHangs.CountAsync();
        ViewBag.TotalRevenue = await _context.DonHangs
            .Where(x => x.TrangThaiThanhToan == 1 && x.TrangThaiDon != 6)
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
            .Include(x => x.NguoiXacNhanNavigation)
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

        var model = new OrderEditViewModel
        {
            MaDonHang = order.MaDonHang,
            SoDonHang = order.SoDonHang,
            TenNguoiNhan = order.TenNguoiNhan,
            TongTien = order.TongTien,
            NgayTao = order.NgayTao,
            TrangThaiDon = order.TrangThaiDon,
            TrangThaiThanhToan = order.TrangThaiThanhToan,
            GhiChu = order.GhiChu,
            LyDoHuy = order.LyDoHuy
        };

        LoadOrderEditSelectLists(model);
        return View(model);
    }

    // POST: /Orders/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, OrderEditViewModel model)
    {
        if (id != model.MaDonHang)
            return NotFound();

        var order = await _context.DonHangs
            .FirstOrDefaultAsync(x => x.MaDonHang == id);

        if (order == null)
            return NotFound();

        model.SoDonHang = order.SoDonHang;
        model.TenNguoiNhan = order.TenNguoiNhan;
        model.TongTien = order.TongTien;
        model.NgayTao = order.NgayTao;

        if (!OrderStatusHelper.IsValidOrderStatus(model.TrangThaiDon))
        {
            ModelState.AddModelError(nameof(model.TrangThaiDon), "Trạng thái đơn hàng không hợp lệ.");
        }

        if (!OrderStatusHelper.IsValidPaymentStatus(model.TrangThaiThanhToan))
        {
            ModelState.AddModelError(nameof(model.TrangThaiThanhToan), "Trạng thái thanh toán không hợp lệ.");
        }

        if (model.TrangThaiDon == 6 && string.IsNullOrWhiteSpace(model.LyDoHuy))
        {
            ModelState.AddModelError(
                nameof(model.LyDoHuy),
                "Vui lòng nhập lý do hủy khi chuyển đơn hàng sang trạng thái Đã hủy.");
        }

        if (!ModelState.IsValid)
        {
            LoadOrderEditSelectLists(model);
            return View(model);
        }

        byte oldStatus = order.TrangThaiDon;
        int? currentAdminId = GetCurrentAdminId();

        order.TrangThaiDon = model.TrangThaiDon;
        order.TrangThaiThanhToan = model.TrangThaiThanhToan;
        order.GhiChu = string.IsNullOrWhiteSpace(model.GhiChu)
            ? null
            : model.GhiChu.Trim();
        order.LyDoHuy = model.TrangThaiDon == 6
            ? model.LyDoHuy?.Trim()
            : (string.IsNullOrWhiteSpace(model.LyDoHuy) ? null : model.LyDoHuy.Trim());
        order.NgayCapNhat = DateTime.Now;

        if (model.TrangThaiDon == 1 && currentAdminId.HasValue)
        {
            order.NguoiXacNhan = currentAdminId.Value;
        }

        if (oldStatus != model.TrangThaiDon)
        {
            var historyNote = model.TrangThaiDon == 6
                ? $"Hủy đơn hàng: {order.LyDoHuy}"
                : (order.GhiChu ?? "Quản trị viên cập nhật trạng thái đơn hàng.");

            _context.LichSuTrangThaiDonHangs.Add(
                new LichSuTrangThaiDonHang
                {
                    MaDonHang = order.MaDonHang,
                    TrangThaiCu = oldStatus,
                    TrangThaiMoi = model.TrangThaiDon,
                    NguoiThayDoi = currentAdminId,
                    GhiChu = historyNote,
                    NgayThayDoi = DateTime.Now
                });
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, DbExceptionHelper.GetFriendlyMessage(ex));
            LoadOrderEditSelectLists(model);
            return View(model);
        }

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

        var refs = await GetOrderReferencesAsync(id.Value);
        ViewBag.HasReferences = refs.HasAny;
        ViewBag.ReferenceReasons = refs.Reasons;

        return View(order);
    }

    // POST: /Orders/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var order = await _context.DonHangs
            .FirstOrDefaultAsync(x => x.MaDonHang == id);

        if (order == null)
            return NotFound();

        var refs = await GetOrderReferencesAsync(id);
        if (refs.HasAny)
        {
            TempData["Error"] =
                $"Không thể xóa đơn hàng vì đã phát sinh dữ liệu liên quan: {string.Join(", ", refs.Reasons)}.";

            return RedirectToAction(nameof(Delete), new { id });
        }

        _context.DonHangs.Remove(order);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            TempData["Error"] = DbExceptionHelper.GetFriendlyMessage(
                ex,
                "Không thể xóa đơn hàng do còn dữ liệu giao dịch liên quan.");
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Success"] = "Xóa đơn hàng thành công.";
        return RedirectToAction(nameof(Index));
    }

    private int? GetCurrentAdminId()
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(rawId, out var adminId) ? adminId : null;
    }

    private static void LoadOrderEditSelectLists(OrderEditViewModel model)
    {
        model.DanhSachTrangThaiDon = OrderStatusHelper.GetOrderStatusSelectList(model.TrangThaiDon);
        model.DanhSachTrangThaiThanhToan = OrderStatusHelper.GetPaymentStatusSelectList(model.TrangThaiThanhToan);
    }

    private async Task<(bool HasAny, List<string> Reasons)> GetOrderReferencesAsync(int orderId)
    {
        var reasons = new List<string>();

        if (await _context.ChiTietDonHangs.AnyAsync(x => x.MaDonHang == orderId))
            reasons.Add("Chi tiết sản phẩm");
        if (await _context.LichSuTrangThaiDonHangs.AnyAsync(x => x.MaDonHang == orderId))
            reasons.Add("Lịch sử trạng thái");
        if (await _context.ThanhToans.AnyAsync(x => x.MaDonHang == orderId))
            reasons.Add("Giao dịch thanh toán");
        if (await _context.GiaoHangs.AnyAsync(x => x.MaDonHang == orderId))
            reasons.Add("Thông tin giao hàng");
        if (await _context.PhieuXuatKhos.AnyAsync(x => x.MaDonHang == orderId))
            reasons.Add("Phiếu xuất kho");

        return (reasons.Count > 0, reasons);
    }
}
