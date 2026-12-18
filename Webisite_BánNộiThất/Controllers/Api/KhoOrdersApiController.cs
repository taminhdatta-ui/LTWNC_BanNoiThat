using Website_BánNộiThất.Data;
using Website_BánNộiThất.Helpers;
using Website_BánNộiThất.Models.Api.Kho;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Controllers.Api.Kho;

[ApiController]
[Route("api/warehouse/orders")]
public class KhoOrdersApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;
    private readonly KhoOrderWorkflowService _workflow;

    public KhoOrdersApiController(FurniturioDbContext db, KhoOrderWorkflowService workflow)
    {
        _db = db;
        _workflow = workflow;
    }

    [HttpGet]
    public async Task<ActionResult<OrdersListResponseDto>> GetOrders([FromQuery] string status = "pending", [FromQuery] string? search = null)
    {
        var allRelevant = await _db.DonHangs
            .Include(o => o.ChiTiets).ThenInclude(c => c.SanPham!).ThenInclude(p => p.HinhAnhs)
            .Include(o => o.PhieuXuatKho)
            .Where(o => o.TrangThaiDon >= 1 && o.TrangThaiDon <= 5)
            .OrderBy(o => o.TrangThaiDon)
            .ThenByDescending(o => o.NgayTao)
            .ToListAsync();

        IEnumerable<DonHang> filtered = status switch
        {
            "confirmed" => allRelevant.Where(o => o.TrangThaiDon == 1),
            "preparing" => allRelevant.Where(o => o.TrangThaiDon == 2),
            "ready" => allRelevant.Where(o => o.TrangThaiDon == 3),
            "all" => allRelevant,
            _ => allRelevant.Where(o => o.TrangThaiDon == 1 || o.TrangThaiDon == 2)
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(o =>
                o.SoDonHang.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                o.TenNguoiNhan.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                o.SdtNguoiNhan.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                o.ChiTiets.Any(c => c.TenSanPham.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        return Ok(new OrdersListResponseDto
        {
            Orders = filtered.Select(WarehouseMapper.MapOrder).ToList(),
            CountAllRelevant = allRelevant.Count(o => o.TrangThaiDon is 1 or 2 or 3),
            CountConfirmed = allRelevant.Count(o => o.TrangThaiDon == 1),
            CountPreparing = allRelevant.Count(o => o.TrangThaiDon == 2),
            CountReadyToShip = allRelevant.Count(o => o.TrangThaiDon == 3)
        });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDetailResponseDto>> GetOrderDetail(int id)
    {
        var userId = AuthService.GetCurrentUserId(User);
        var staff = userId.HasValue
            ? await _db.NhanVienKhos.Include(n => n.Kho).FirstOrDefaultAsync(n => n.MaNguoiDung == userId.Value)
            : null;
        staff ??= await _db.NhanVienKhos.Include(n => n.Kho).FirstOrDefaultAsync();

        var order = await _db.DonHangs
            .Include(o => o.ChiTiets).ThenInclude(c => c.SanPham!).ThenInclude(p => p.HinhAnhs)
            .Include(o => o.LichSuTrangThais.OrderBy(l => l.NgayThayDoi)).ThenInclude(l => l.NguoiThayDoiNavigation)
            .Include(o => o.PhieuXuatKho)
            .FirstOrDefaultAsync(o => o.MaDonHang == id);

        if (order == null) return NotFound(new ApiResultDto { Ok = false, Message = "Không tìm thấy đơn hàng." });

        var productIds = order.ChiTiets.Select(c => c.MaSanPham).Distinct().ToList();
        var khoId = staff?.MaKho ?? await _db.Khos.Select(k => k.MaKho).FirstOrDefaultAsync();
        var availMap = await _db.TonKhos
            .Where(t => t.MaKho == khoId && productIds.Contains(t.MaSanPham))
            .ToDictionaryAsync(t => t.MaSanPham, t => t.SoLuongKhaDung);

        return Ok(new OrderDetailResponseDto
        {
            Order = WarehouseMapper.MapOrder(order),
            WarehouseName = staff?.Kho?.TenKho ?? "Kho trung tâm",
            AvailableByProduct = availMap,
            StatusHistories = order.LichSuTrangThais.Select(h => new OrderStatusHistoryDto
            {
                TrangThaiMoi = h.TrangThaiMoi,
                GhiChu = h.GhiChu,
                NgayThayDoi = h.NgayThayDoi,
                NguoiThayDoiTen = h.NguoiThayDoiNavigation?.HoTen ?? "Hệ thống"
            }).ToList()
        });
    }

    [HttpPost("{id:int}/start-preparing")]
    public async Task<ActionResult<ApiResultDto>> StartPreparing(int id, [FromBody] OrderActionRequestDto? request)
    {
        var userId = AuthService.GetCurrentUserId(User);
        var staff = userId.HasValue
            ? await _db.NhanVienKhos.FirstOrDefaultAsync(n => n.MaNguoiDung == userId.Value)
            : null;
        staff ??= await _db.NhanVienKhos.FirstOrDefaultAsync();

        if (staff == null)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Chưa có hồ sơ nhân viên kho để xử lý đơn hàng." });

        var (ok, msg) = await _workflow.StartPreparingOrderAsync(id, staff.MaNguoiDung, request?.GhiChu);
        return ok ? Ok(new ApiResultDto { Ok = true, Message = msg }) : BadRequest(new ApiResultDto { Ok = false, Message = msg });
    }

    [HttpPost("{id:int}/export")]
    public async Task<ActionResult<ApiResultDto>> PrepareAndExport(int id, [FromBody] OrderActionRequestDto? request)
    {
        var userId = AuthService.GetCurrentUserId(User);
        var staff = userId.HasValue
            ? await _db.NhanVienKhos.FirstOrDefaultAsync(n => n.MaNguoiDung == userId.Value)
            : null;
        staff ??= await _db.NhanVienKhos.FirstOrDefaultAsync();

        if (staff == null)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Chưa có hồ sơ nhân viên kho để xuất kho." });

        var (ok, msg) = await _workflow.PrepareAndExportOrderAsync(id, staff.MaNguoiDung, request?.GhiChu);
        return ok ? Ok(new ApiResultDto { Ok = true, Message = msg }) : BadRequest(new ApiResultDto { Ok = false, Message = msg });
    }
}
