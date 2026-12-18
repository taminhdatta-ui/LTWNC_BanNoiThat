using Furniturio_Kho_API.Data;
using Furniturio_Kho_API.Helpers;
using Furniturio_Kho_API.Models.DTOs;
using Furniturio_Kho_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Furniturio_Kho_API.Controllers;

[ApiController]
[Route("api/warehouse")]
public class WarehouseDashboardController : ControllerBase
{
    private readonly FurniturioDbContext _db;

    public WarehouseDashboardController(FurniturioDbContext db)
    {
        _db = db;
    }

    [HttpGet("badges")]
    public async Task<ActionResult<SidebarBadgesDto>> GetBadges()
    {
        return Ok(new SidebarBadgesDto
        {
            PendingOrderBadge = await _db.DonHangs.CountAsync(o => o.TrangThaiDon == 1 || o.TrangThaiDon == 2),
            LowStockBadge = await _db.TonKhos.CountAsync(t => t.SoLuongKhaDung <= t.MucTonToiThieu),
            DefectBadge = await _db.LichSuTonKhos.CountAsync(l => l.LoaiThamChieu == "DEFECT_PENDING")
        });
    }

    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardResponseDto>> GetDashboard()
    {
        var userId = AuthService.GetCurrentUserId(User);
        var staff = userId.HasValue
            ? await _db.NhanVienKhos.Include(n => n.Kho).Include(n => n.NguoiDung).FirstOrDefaultAsync(n => n.MaNguoiDung == userId.Value)
            : null;
        staff ??= await _db.NhanVienKhos.Include(n => n.Kho).Include(n => n.NguoiDung).FirstOrDefaultAsync();

        var inventory = await _db.TonKhos
            .Include(t => t.Kho)
            .Include(t => t.SanPham!).ThenInclude(p => p.HinhAnhs)
            .Include(t => t.SanPham!).ThenInclude(p => p.DanhMuc)
            .OrderBy(t => t.SoLuongKhaDung)
            .ToListAsync();

        var pendingOrders = await _db.DonHangs
            .Include(o => o.ChiTiets).ThenInclude(c => c.SanPham!).ThenInclude(p => p.HinhAnhs)
            .Include(o => o.PhieuXuatKho)
            .Where(o => o.TrangThaiDon == 1 || o.TrangThaiDon == 2)
            .OrderBy(o => o.NgayTao)
            .ToListAsync();

        var lowStocks = inventory.Where(t => t.SoLuongKhaDung <= t.MucTonToiThieu).ToList();

        var recentHistories = await _db.LichSuTonKhos
            .Include(l => l.SanPham)
            .Include(l => l.Kho)
            .Include(l => l.NguoiTaoNavigation)
            .OrderByDescending(l => l.NgayTao)
            .Take(6)
            .ToListAsync();

        var defectPendingCount = await _db.LichSuTonKhos.CountAsync(l => l.LoaiThamChieu == "DEFECT_PENDING");

        return Ok(new DashboardResponseDto
        {
            DisplayName = User.Identity?.Name ?? staff?.NguoiDung?.HoTen ?? "Nhân viên kho",
            WarehouseName = staff?.Kho?.TenKho ?? "Kho Đà Nẵng",
            TotalSkuCount = inventory.Count,
            TotalUnitCount = inventory.Sum(t => t.SoLuongTon),
            PendingOrderCount = pendingOrders.Count,
            LowStockCount = lowStocks.Count,
            DefectPendingCount = defectPendingCount,
            RecentOrders = pendingOrders.Take(5).Select(WarehouseMapper.MapOrder).ToList(),
            LowStockItems = lowStocks.Take(6).Select(WarehouseMapper.MapInventory).ToList(),
            RecentHistories = recentHistories.Select(WarehouseMapper.MapHistory).ToList()
        });
    }
}
