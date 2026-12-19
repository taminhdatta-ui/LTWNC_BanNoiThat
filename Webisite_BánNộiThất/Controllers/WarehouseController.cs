using System.Diagnostics;
using Website_BánNộiThất.Models;
using Website_BánNộiThất.Models.ViewModels;
using Website_BánNộiThất.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;

namespace Website_BánNộiThất.Controllers;

[Authorize(Roles = "NhanVienKho")]
public class WarehouseController : Controller
{
    private readonly KhoApiClient _api;
    private readonly FurniturioDbContext _db;
    private readonly IWebHostEnvironment _env;

    public WarehouseController(KhoApiClient api, FurniturioDbContext db, IWebHostEnvironment env)
    {
        _api = api;
        _db = db;
        _env = env;
    }

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        try
        {
            if (string.IsNullOrEmpty(AuthService.GetAccessToken(User)))
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                context.Result = RedirectToAction("Login", "Account");
                return;
            }

            var badges = await _api.GetBadgesAsync();
            ViewBag.PendingOrderBadge = badges.PendingOrderBadge;
            ViewBag.LowStockBadge = badges.LowStockBadge;
            ViewBag.DefectBadge = badges.DefectBadge;
        }
        catch (ApiUnauthorizedException)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            context.Result = RedirectToAction("Login", "Account");
            return;
        }
        catch
        {
            ViewBag.PendingOrderBadge = 0;
            ViewBag.LowStockBadge = 0;
            ViewBag.DefectBadge = 0;
        }

        try
        {
            await next();
        }
        catch (ApiUnauthorizedException)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            context.Result = RedirectToAction("Login", "Account");
        }
    }

    private IActionResult ApiOfflineRedirect(Exception ex)
    {
        TempData["Error"] = ex is HttpRequestException
            ? "Không kết nối được tới Furniturio_Kho_API. Vui lòng kiểm tra project API đang chạy."
            : ex.Message;
        return View("ApiError");
    }

    // 1. Tổng quan kho
    public async Task<IActionResult> Index()
    {
        try
        {
            var vm = await _api.GetDashboardAsync();
            return View(vm);
        }
        catch (ApiUnauthorizedException)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }
        catch (Exception ex)
        {
            return ApiOfflineRedirect(ex);
        }
    }

    // 2. Đơn hàng cần xử lý
    public async Task<IActionResult> Orders(string status = "pending", string? search = null)
    {
        var vm = await _api.GetOrdersAsync(status, search);
        ViewBag.PendingStockChecks = await LoadPendingStockChecksAsync();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmStockCheck(int maDonHang, bool isEnough, string? note)
    {
        var order = await _db.DonHangs.FirstOrDefaultAsync(x => x.MaDonHang == maDonHang);
        if (order == null) return NotFound();

        var checkerName = User.Identity?.Name ?? "Nhân viên kho";
        WarehouseStockCheckHelper.ConfirmCheck(_env.ContentRootPath, maDonHang, isEnough, checkerName, note);

        int? userId = AuthService.GetCurrentUserId(User);
        _db.Set<Website_BánNộiThất.Models.Entities.LichSuTrangThaiDonHang>().Add(new Website_BánNộiThất.Models.Entities.LichSuTrangThaiDonHang
        {
            MaDonHang = order.MaDonHang,
            TrangThaiCu = order.TrangThaiDon,
            TrangThaiMoi = order.TrangThaiDon,
            NguoiThayDoi = userId,
            GhiChu = isEnough
                ? $"Nhân viên kho ({checkerName}) xác nhận: Hàng đã đủ."
                : $"Nhân viên kho ({checkerName}) báo: Thiếu hàng.",
            NgayThayDoi = DateTime.Now
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = isEnough
            ? $"Đã xác nhận đủ hàng cho đơn #{order.SoDonHang} gửi về Admin."
            : $"Đã báo thiếu hàng cho đơn #{order.SoDonHang} gửi về Admin.";
        return RedirectToAction(nameof(Orders));
    }

    private async Task<List<WarehouseStockCheckItemVm>> LoadPendingStockChecksAsync()
    {
        var pending = WarehouseStockCheckHelper.GetPendingRequests(_env.ContentRootPath);
        if (pending.Count == 0) return new();

        var ids = pending.Select(p => p.MaDonHang).ToList();
        var orders = await _db.DonHangs
            .AsNoTracking()
            .Include(o => o.ChiTiets)
                .ThenInclude(c => c.SanPham)
                    .ThenInclude(s => s!.TonKhos)
            .Where(o => ids.Contains(o.MaDonHang))
            .ToListAsync();

        var orderMap = orders.ToDictionary(o => o.MaDonHang);
        var result = new List<WarehouseStockCheckItemVm>();
        foreach (var req in pending)
        {
            if (!orderMap.TryGetValue(req.MaDonHang, out var o)) continue;
            result.Add(new WarehouseStockCheckItemVm
            {
                Request = req,
                CustomerName = o.TenNguoiNhan,
                TrangThaiDon = o.TrangThaiDon,
                Lines = o.ChiTiets.Select(c => new WarehouseStockCheckLineVm
                {
                    TenSanPham = c.TenSanPham,
                    SoLuongDat = c.SoLuong,
                    TonKhaDung = c.SanPham?.TonKhos.Sum(t => t.SoLuongKhaDung) ?? 0
                }).ToList()
            });
        }
        return result;
    }

    public async Task<IActionResult> OrderDetail(int id)
    {
        var vm = await _api.GetOrderDetailAsync(id);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartPreparing(int maDonHang, string? ghiChu, string? returnAction = null)
    {
        var (ok, msg, _) = await _api.StartPreparingAsync(maDonHang, ghiChu);
        TempData[ok ? "Success" : "Error"] = msg;

        if (returnAction == nameof(OrderDetail))
            return RedirectToAction(nameof(OrderDetail), new { id = maDonHang });
        if (returnAction == nameof(Exports))
            return RedirectToAction(nameof(Exports));
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PrepareAndExport(int maDonHang, string? ghiChu, string? returnAction = null)
    {
        var (ok, msg, _) = await _api.ExportOrderAsync(maDonHang, ghiChu);
        TempData[ok ? "Success" : "Error"] = msg;

        if (returnAction == nameof(OrderDetail))
            return RedirectToAction(nameof(OrderDetail), new { id = maDonHang });
        if (returnAction == nameof(Exports))
            return RedirectToAction(nameof(Exports));
        if (returnAction == nameof(Index))
            return RedirectToAction(nameof(Index));
        return RedirectToAction(nameof(Orders));
    }

    // 3. Tồn kho
    public async Task<IActionResult> Inventory(string? search = null, int? categoryId = null, string? stockFilter = null)
    {
        var vm = await _api.GetInventoryAsync(search, categoryId, stockFilter);
        return View(vm);
    }

    // 4. Nhập kho
    public async Task<IActionResult> Imports(string? status = null, int? productId = null)
    {
        var vm = await _api.GetImportsAsync(status, productId);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateImport(int maNhaCungCap, int maSanPham, int soLuong, decimal donGiaNhap, string? ghiChu, bool completeNow = true)
    {
        var (ok, msg, createdId) = await _api.CreateImportAsync(maNhaCungCap, maSanPham, soLuong, donGiaNhap, ghiChu, completeNow);
        TempData[ok ? "Success" : "Error"] = msg;

        if ((!completeNow || !ok) && createdId.HasValue)
            return RedirectToAction(nameof(ImportDetail), new { id = createdId.Value });
        return RedirectToAction(nameof(Imports));
    }

    public async Task<IActionResult> ImportDetail(int id)
    {
        var vm = await _api.GetImportDetailAsync(id);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddImportItem(int maPhieuNhap, int maSanPham, int soLuong, decimal donGiaNhap)
    {
        var (ok, msg, _) = await _api.AddImportItemAsync(maPhieuNhap, maSanPham, soLuong, donGiaNhap);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ImportDetail), new { id = maPhieuNhap });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveImportItem(int maPhieuNhap, int maChiTiet)
    {
        var (ok, msg, _) = await _api.RemoveImportItemAsync(maPhieuNhap, maChiTiet);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ImportDetail), new { id = maPhieuNhap });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteImport(int maPhieuNhap)
    {
        var (ok, msg, _) = await _api.CompleteImportAsync(maPhieuNhap);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ImportDetail), new { id = maPhieuNhap });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelImport(int maPhieuNhap)
    {
        var (ok, msg, _) = await _api.CancelImportAsync(maPhieuNhap);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Imports));
    }

    // 5. Xuất kho
    public async Task<IActionResult> Exports(string? status = null, string? search = null)
    {
        var vm = await _api.GetExportsAsync(status, search);
        return View(vm);
    }

    public async Task<IActionResult> ExportDetail(int id)
    {
        var vm = await _api.GetExportDetailAsync(id);
        return vm == null ? NotFound() : View(vm);
    }

    // 6. Kiểm kê kho
    public async Task<IActionResult> Stocktake(string? search = null, int? categoryId = null)
    {
        var vm = await _api.GetStocktakeAsync(search, categoryId);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdjustStock(int maKho, int maSanPham, int newQuantity, string? ghiChu, string? returnAction = null)
    {
        var (ok, msg, _) = await _api.AdjustStockAsync(maKho, maSanPham, newQuantity, ghiChu);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(returnAction == nameof(Inventory) ? nameof(Inventory) : nameof(Stocktake));
    }

    // 7. Hàng lỗi / hỏng
    public async Task<IActionResult> Defects(string? status = null)
    {
        var vm = await _api.GetDefectsAsync(status);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportDefect(int maSanPham, int soLuong, string lyDo, string huongXuLy, string? ghiChu)
    {
        var (ok, msg, _) = await _api.ReportDefectAsync(maSanPham, soLuong, lyDo, huongXuLy, ghiChu);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Defects));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResolveDefect(long maGiaoDichKho, bool nhapLaiKho = false)
    {
        var (ok, msg, _) = await _api.ResolveDefectAsync(maGiaoDichKho, nhapLaiKho);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Defects));
    }

    // 8. Lịch sử xuất nhập
    public async Task<IActionResult> History(string? search = null, string? type = null, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var vm = await _api.GetHistoryAsync(search, type, fromDate, toDate);
        return View(vm);
    }

    // 9. Hồ sơ nhân viên kho
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var vm = await _api.GetProfileAsync();
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(WarehouseProfileVm model)
    {
        if (!ModelState.IsValid)
        {
            var current = await _api.GetProfileAsync();
            model.MaNhanVien = current.MaNhanVien;
            model.ChucVu = current.ChucVu;
            model.TenKho = current.TenKho;
            model.DiaChiKho = current.DiaChiKho;
            model.NgayVaoLam = current.NgayVaoLam;
            model.TenVaiTro = current.TenVaiTro;
            return View("Profile", model);
        }

        var (ok, msg, data) = await _api.UpdateProfileAsync(model);
        TempData[ok ? "Success" : "Error"] = msg;

        if (ok && data != null)
            await AuthService.SignInUserAsync(HttpContext, data.User, data.Token, false);

        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmNewPassword)
    {
        var (ok, msg, _) = await _api.ChangePasswordAsync(currentPassword, newPassword, confirmNewPassword);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Profile));
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
