using System.Security.Claims;
using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Areas.Admin.Helpers;
using Website_BánNộiThất.Areas.Admin.Models.Entities;
using Website_BánNộiThất.Areas.Admin.ViewModels.Orders;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "QuanTri")]
public class OrdersController : Controller
{
    private readonly QuanLyNoiThatContext _context;
    private readonly DeliveryDbContext _deliveryDb;
    private readonly IWebHostEnvironment _env;

    public OrdersController(QuanLyNoiThatContext context, DeliveryDbContext deliveryDb, IWebHostEnvironment env)
    {
        _context = context;
        _deliveryDb = deliveryDb;
        _env = env;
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

        ViewBag.Shippers = await _context.NguoiDungs
            .AsNoTracking()
            .Where(u => u.MaVaiTroNavigation.TenVaiTro == "NhanVienGiaoHang" && u.TrangThai == 1)
            .OrderBy(u => u.HoTen)
            .ToListAsync();

        ViewBag.AssignedDeliveryOrder = await _deliveryDb.DonHangs
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.OrderCode == order.SoDonHang);

        ViewBag.StockCheckRequest = WarehouseStockCheckHelper.GetByOrderId(_env.ContentRootPath, order.MaDonHang);

        return View(order);
    }

    // POST: /Orders/RequestWarehouseStockCheck
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestWarehouseStockCheck(int id)
    {
        var order = await _context.DonHangs.FirstOrDefaultAsync(x => x.MaDonHang == id);
        if (order == null)
            return NotFound();

        if (order.TrangThaiDon == 6 || order.TrangThaiDon == 7)
        {
            TempData["Error"] = "Không thể gửi yêu cầu kiểm tra kho cho đơn hàng đã hủy hoặc hoàn trả.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var adminName = User.Identity?.Name ?? "Quản trị viên";
        WarehouseStockCheckHelper.RequestCheck(_env.ContentRootPath, order.MaDonHang, order.SoDonHang, adminName);

        int? adminUserId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;
        _context.LichSuTrangThaiDonHangs.Add(new LichSuTrangThaiDonHang
        {
            MaDonHang = order.MaDonHang,
            TrangThaiCu = order.TrangThaiDon,
            TrangThaiMoi = order.TrangThaiDon,
            NguoiThayDoi = adminUserId,
            GhiChu = "Admin đã gửi yêu cầu kiểm tra đủ hàng cho nhân viên kho.",
            NgayThayDoi = DateTime.Now
        });
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Đã gửi yêu cầu kiểm tra đủ hàng cho đơn {order.SoDonHang} tới Nhân viên kho.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Orders/SendToShipper
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendToShipper(int id, int shipperUserId, string? scheduledWindow)
    {
        var order = await _context.DonHangs
            .Include(x => x.ChiTietDonHangs)
                .ThenInclude(c => c.MaSanPhamNavigation)
            .FirstOrDefaultAsync(x => x.MaDonHang == id);

        if (order == null)
            return NotFound();

        if (order.TrangThaiDon == 6 || order.TrangThaiDon == 7)
        {
            TempData["Error"] = "Không thể gửi đơn hàng đã hủy hoặc hoàn trả cho nhân viên giao hàng.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var shipper = await _context.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.MaNguoiDung == shipperUserId && u.MaVaiTroNavigation.TenVaiTro == "NhanVienGiaoHang");

        if (shipper == null)
        {
            TempData["Error"] = "Vui lòng chọn nhân viên giao hàng hợp lệ.";
            return RedirectToAction(nameof(Details), new { id });
        }

        int? adminUserId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;
        var now = DateTime.Now;

        if (order.TrangThaiDon == 0)
        {
            byte oldStatus = order.TrangThaiDon;
            order.TrangThaiDon = 1; // Đã xác nhận
            order.NguoiXacNhan = adminUserId;
            order.NgayCapNhat = now;
            _context.LichSuTrangThaiDonHangs.Add(new LichSuTrangThaiDonHang
            {
                MaDonHang = order.MaDonHang,
                TrangThaiCu = oldStatus,
                TrangThaiMoi = 1,
                NguoiThayDoi = adminUserId,
                GhiChu = $"Admin xác nhận và gửi đơn hàng cho nhân viên giao hàng {shipper.HoTen}.",
                NgayThayDoi = now
            });
            await _context.SaveChangesAsync();
        }

        var windowText = string.IsNullOrWhiteSpace(scheduledWindow) ? "08:30 - 11:30" : scheduledWindow.Trim();
        var shipperIdStr = shipper.MaNguoiDung.ToString();

        var existingDelivery = await _deliveryDb.DonHangs
            .Include(d => d.ChiTiets)
            .Include(d => d.LichSus)
            .FirstOrDefaultAsync(d => d.OrderCode == order.SoDonHang);

        if (existingDelivery == null)
        {
            var nextRoute = (await _deliveryDb.DonHangs
                .Where(d => d.ShipperId == shipperIdStr && d.AssignedDate == DateTime.Today)
                .MaxAsync(d => (int?)d.RouteOrder) ?? 0) + 1;

            var district = ExtractDistrict(order.DiaChiGiaoHang);
            var codAmount = string.Equals(order.PhuongThucThanhToan, "COD", StringComparison.OrdinalIgnoreCase) && order.TrangThaiThanhToan != 1
                ? order.TongTien
                : 0m;

            var deliveryRecord = new GiaoHangDonHangRecord
            {
                OrderCode = order.SoDonHang,
                ShipperId = shipperIdStr,
                CustomerName = order.TenNguoiNhan,
                CustomerPhone = order.SdtNguoiNhan,
                DeliveryAddress = order.DiaChiGiaoHang,
                District = district,
                RouteOrder = nextRoute,
                ScheduledWindow = windowText,
                Status = "Assigned",
                CodAmount = codAmount,
                ShippingFee = order.PhiVanChuyen,
                InstallationFee = 0m,
                RequiresInstallation = false,
                AssignedDate = DateTime.Today,
                ChiTiets = order.ChiTietDonHangs.Select(c => new GiaoHangChiTietDonRecord
                {
                    OrderCode = order.SoDonHang,
                    Sku = c.MaSanPhamNavigation?.MaSku ?? $"SP-{c.MaSanPham}",
                    ProductName = c.TenSanPham,
                    Quantity = c.SoLuong,
                    RequiresAssembly = false
                }).ToList(),
                LichSus =
                [
                    new GiaoHangLichSuRecord
                    {
                        OrderCode = order.SoDonHang,
                        Timestamp = now,
                        Status = "Assigned",
                        Note = $"Admin đã gửi đơn hàng cho nhân viên giao hàng {shipper.HoTen}."
                    }
                ]
            };

            _deliveryDb.DonHangs.Add(deliveryRecord);
        }
        else
        {
            existingDelivery.ShipperId = shipperIdStr;
            existingDelivery.ScheduledWindow = windowText;
            _deliveryDb.LichSus.Add(new GiaoHangLichSuRecord
            {
                OrderCode = order.SoDonHang,
                Timestamp = now,
                Status = existingDelivery.Status,
                Note = $"Admin phân công lại đơn hàng cho nhân viên giao hàng {shipper.HoTen}."
            });
        }

        await _deliveryDb.SaveChangesAsync();
        TempData["Success"] = $"Đã xác nhận và gửi thông tin đơn {order.SoDonHang} cho nhân viên giao hàng {shipper.HoTen}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private static string ExtractDistrict(string? address)
    {
        if (string.IsNullOrWhiteSpace(address)) return "Đà Nẵng";
        var parts = address.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length >= 2 ? parts[^2] : address;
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
