using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Models.ViewModels;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers;

[Authorize(Roles = "NhanVienKho,QuanTri")]
public class WarehouseController : Controller
{
    private readonly FurniturioDbContext _db;
    private readonly OrderWorkflowService _workflow;

    public WarehouseController(FurniturioDbContext db, OrderWorkflowService workflow)
    {
        _db = db;
        _workflow = workflow;
    }

    public async Task<IActionResult> Index()
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var staff = await _db.NhanVienKhos.Include(n => n.Kho).Include(n => n.NguoiDung).FirstOrDefaultAsync(n => n.MaNguoiDung == userId);

        var vm = new WarehouseDashboardVm
        {
            StaffProfile = staff,
            OrdersToPrepare = await _db.DonHangs
                .Include(o => o.ChiTiets)
                .Include(o => o.PhieuXuatKho)
                .Where(o => o.TrangThaiDon == 1 || o.TrangThaiDon == 2)
                .OrderBy(o => o.NgayTao)
                .ToListAsync(),
            InventoryItems = await _db.TonKhos
                .Include(t => t.Kho)
                .Include(t => t.SanPham!).ThenInclude(p => p.HinhAnhs)
                .OrderBy(t => t.SoLuongKhaDung)
                .ToListAsync(),
            Receipts = await _db.PhieuNhapKhos
                .Include(p => p.NhaCungCap)
                .Include(p => p.ChiTiets).ThenInclude(c => c.SanPham)
                .OrderByDescending(p => p.NgayTao)
                .Take(10)
                .ToListAsync(),
            Issues = await _db.PhieuXuatKhos
                .Include(p => p.DonHang)
                .Include(p => p.ChiTiets).ThenInclude(c => c.SanPham)
                .OrderByDescending(p => p.NgayTao)
                .Take(10)
                .ToListAsync(),
            Suppliers = await _db.NhaCungCaps.Where(n => n.HoatDong).ToListAsync(),
            Products = await _db.SanPhams.Where(p => p.TrangThai == 1).ToListAsync()
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PrepareAndExport(int maDonHang, string? ghiChu)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var staffId = await _db.NhanVienKhos.AnyAsync(n => n.MaNguoiDung == userId)
            ? userId
            : await _db.NhanVienKhos.Select(n => n.MaNguoiDung).FirstOrDefaultAsync();

        var (ok, msg) = await _workflow.PrepareAndExportOrderAsync(maDonHang, staffId, ghiChu);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAndCompleteImport(int maNhaCungCap, int maSanPham, int soLuong, decimal donGiaNhap, string? ghiChu)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var staff = await _db.NhanVienKhos.FirstOrDefaultAsync(n => n.MaNguoiDung == userId)
                    ?? await _db.NhanVienKhos.FirstOrDefaultAsync();

        if (staff == null)
        {
            TempData["Error"] = "Chưa có hồ sơ nhân viên kho để tạo phiếu nhập.";
            return RedirectToAction(nameof(Index));
        }

        var pn = new PhieuNhapKho
        {
            SoPhieuNhap = $"PN{DateTime.Now:yyMMddHHmmss}",
            MaNhaCungCap = maNhaCungCap,
            MaKho = staff.MaKho,
            NguoiTao = staff.MaNguoiDung,
            TrangThai = 0,
            GhiChu = ghiChu ?? "Nhập hàng bổ sung",
            NgayTao = DateTime.Now
        };
        _db.PhieuNhapKhos.Add(pn);
        await _db.SaveChangesAsync();

        _db.ChiTietPhieuNhaps.Add(new ChiTietPhieuNhap
        {
            MaPhieuNhap = pn.MaPhieuNhap,
            MaSanPham = maSanPham,
            SoLuong = Math.Max(1, soLuong),
            DonGiaNhap = Math.Max(0, donGiaNhap)
        });
        await _db.SaveChangesAsync();

        await _workflow.CompleteStockReceiptViaProcedureAsync(pn.MaPhieuNhap, staff.MaNguoiDung);
        TempData["Success"] = $"Đã nhập kho thành công (+{soLuong} sản phẩm, phiếu {pn.SoPhieuNhap}).";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdjustStock(int maKho, int maSanPham, int newQuantity, string? ghiChu)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var tk = await _db.TonKhos.FirstOrDefaultAsync(t => t.MaKho == maKho && t.MaSanPham == maSanPham);
        if (tk != null && newQuantity >= tk.SoLuongGiuCho)
        {
            int delta = newQuantity - tk.SoLuongTon;
            if (delta != 0)
            {
                tk.SoLuongTon = newQuantity;
                tk.NgayCapNhat = DateTime.Now;
                _db.LichSuTonKhos.Add(new LichSuTonKho
                {
                    MaKho = maKho,
                    MaSanPham = maSanPham,
                    LoaiGiaoDich = "ADJUST",
                    SoLuongThayDoi = delta,
                    NguoiTao = userId,
                    GhiChu = ghiChu ?? "Kiểm kê điều chỉnh tồn kho",
                    NgayTao = DateTime.Now
                });
                await _db.SaveChangesAsync();
                TempData["Success"] = "Đã cập nhật tồn kho.";
            }
        }
        return RedirectToAction(nameof(Index));
    }
}
