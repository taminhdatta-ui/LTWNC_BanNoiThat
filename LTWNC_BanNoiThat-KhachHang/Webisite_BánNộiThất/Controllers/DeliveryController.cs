using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Models.ViewModels;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers;

[Authorize(Roles = "NhanVienGiaoHang,QuanTri")]
public class DeliveryController : Controller
{
    private readonly FurniturioDbContext _db;
    private readonly OrderWorkflowService _workflow;

    public DeliveryController(FurniturioDbContext db, OrderWorkflowService workflow)
    {
        _db = db;
        _workflow = workflow;
    }

    public async Task<IActionResult> Index()
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var shipper = await _db.NhanVienGiaoHangs.Include(n => n.NguoiDung).FirstOrDefaultAsync(n => n.MaNguoiDung == userId);

        var query = _db.GiaoHangs
            .Include(g => g.DonHang!).ThenInclude(d => d.ChiTiets)
            .Include(g => g.NhanVienGiao!).ThenInclude(nv => nv.NguoiDung)
            .AsQueryable();

        if (!User.IsInRole("QuanTri"))
            query = query.Where(g => g.MaNhanVienGiao == userId);

        var all = await query.OrderByDescending(g => g.NgayTao).ToListAsync();

        var vm = new DeliveryDashboardVm
        {
            ShipperProfile = shipper,
            ActiveDeliveries = all.Where(g => g.TrangThai is 1 or 2).ToList(),
            CompletedDeliveries = all.Where(g => g.TrangThai is 3 or 4 or 5).ToList(),
            TotalCodCollected = all.Where(g => g.DaThuHo).Sum(g => g.TienThuHo),
            PendingCodToCollect = all.Where(g => g.TrangThai is 1 or 2 && !g.DaThuHo).Sum(g => g.TienThuHo)
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPickup(int maGiaoHang)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var gh = await _db.GiaoHangs.Include(g => g.DonHang).FirstOrDefaultAsync(g => g.MaGiaoHang == maGiaoHang);
        if (gh == null || gh.DonHang == null) return NotFound();
        if (!User.IsInRole("QuanTri") && gh.MaNhanVienGiao != userId) return Forbid();

        if (gh.DonHang.TrangThaiDon == 3)
            await _workflow.UpdateOrderStatusViaProcedureAsync(gh.MaDonHang, 4, userId, "Nhân viên giao hàng đã nhận bàn giao");

        gh.TrangThai = 2;
        gh.NgayLayHang = DateTime.Now;
        _db.NhatKyGiaoHangs.Add(new NhatKyGiaoHang
        {
            MaGiaoHang = gh.MaGiaoHang,
            TrangThai = 2,
            GhiChu = "Đã nhận hàng bàn giao từ kho, bắt đầu giao",
            NguoiTao = userId,
            NgayTao = DateTime.Now
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã xác nhận nhận hàng giao đơn #{gh.DonHang.SoDonHang}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteDelivery(int maGiaoHang, bool daThuHo)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var gh = await _db.GiaoHangs.Include(g => g.DonHang!).ThenInclude(d => d.ThanhToans).FirstOrDefaultAsync(g => g.MaGiaoHang == maGiaoHang);
        if (gh == null || gh.DonHang == null) return NotFound();
        if (!User.IsInRole("QuanTri") && gh.MaNhanVienGiao != userId) return Forbid();

        if (gh.DonHang.TrangThaiDon == 4)
            await _workflow.UpdateOrderStatusViaProcedureAsync(gh.MaDonHang, 5, userId, "Giao hàng thành công");

        gh.TrangThai = 3;
        gh.NgayGiaoXong = DateTime.Now;
        gh.DaThuHo = gh.TienThuHo > 0 ? daThuHo : false;

        if (gh.DaThuHo || gh.DonHang.TrangThaiThanhToan == 1)
        {
            gh.DonHang.TrangThaiThanhToan = 1;
            var tt = gh.DonHang.ThanhToans.FirstOrDefault();
            if (tt != null && tt.TrangThai != 1)
            {
                tt.TrangThai = 1;
                tt.NgayThanhToan = DateTime.Now;
            }
        }

        _db.NhatKyGiaoHangs.Add(new NhatKyGiaoHang
        {
            MaGiaoHang = gh.MaGiaoHang,
            TrangThai = 3,
            GhiChu = gh.DaThuHo ? $"Giao thành công, đã thu hộ {gh.TienThuHo:N0}đ" : "Giao thành công",
            NguoiTao = userId,
            NgayTao = DateTime.Now
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Hoàn tất giao đơn #{gh.DonHang.SoDonHang}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FailDelivery(int maGiaoHang, string lyDoThatBai)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var gh = await _db.GiaoHangs.Include(g => g.DonHang).FirstOrDefaultAsync(g => g.MaGiaoHang == maGiaoHang);
        if (gh == null || gh.DonHang == null) return NotFound();
        if (!User.IsInRole("QuanTri") && gh.MaNhanVienGiao != userId) return Forbid();

        gh.TrangThai = 4;
        gh.LyDoThatBai = string.IsNullOrWhiteSpace(lyDoThatBai) ? "Khách không nghe máy / hẹn lại" : lyDoThatBai.Trim();
        _db.NhatKyGiaoHangs.Add(new NhatKyGiaoHang
        {
            MaGiaoHang = gh.MaGiaoHang,
            TrangThai = 4,
            GhiChu = $"Giao thất bại: {gh.LyDoThatBai}",
            NguoiTao = userId,
            NgayTao = DateTime.Now
        });
        await _db.SaveChangesAsync();
        TempData["Error"] = $"Đã ghi nhận giao không thành công cho đơn #{gh.DonHang.SoDonHang}.";
        return RedirectToAction(nameof(Index));
    }
}
