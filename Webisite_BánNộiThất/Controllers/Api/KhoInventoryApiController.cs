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
[Route("api/warehouse/inventory")]
public class KhoInventoryApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;

    public KhoInventoryApiController(FurniturioDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<InventoryListResponseDto>> GetInventory(
        [FromQuery] string? search = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] string? stockFilter = null,
        [FromQuery] bool onlyMyWarehouse = false)
    {
        var userId = AuthService.GetCurrentUserId(User);
        var staff = userId.HasValue
            ? await _db.NhanVienKhos.Include(n => n.Kho).FirstOrDefaultAsync(n => n.MaNguoiDung == userId.Value)
            : null;
        staff ??= await _db.NhanVienKhos.Include(n => n.Kho).FirstOrDefaultAsync();

        var query = _db.TonKhos
            .Include(t => t.Kho)
            .Include(t => t.SanPham!).ThenInclude(p => p.DanhMuc)
            .Include(t => t.SanPham!).ThenInclude(p => p.HinhAnhs)
            .AsQueryable();

        if (onlyMyWarehouse && staff != null)
            query = query.Where(t => t.MaKho == staff.MaKho);

        var all = await query
            .OrderBy(t => t.SoLuongKhaDung)
            .ThenBy(t => t.SanPham!.TenSanPham)
            .ToListAsync();

        IEnumerable<TonKho> filtered = all;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(t =>
                t.SanPham != null &&
                (t.SanPham.TenSanPham.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                 t.SanPham.MaSKU.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        if (categoryId.HasValue)
            filtered = filtered.Where(t => t.SanPham != null && t.SanPham.MaDanhMuc == categoryId.Value);

        filtered = stockFilter switch
        {
            "low" => filtered.Where(t => t.SoLuongKhaDung > 0 && t.SoLuongKhaDung <= t.MucTonToiThieu),
            "out" => filtered.Where(t => t.SoLuongKhaDung <= 0),
            "ok" => filtered.Where(t => t.SoLuongKhaDung > t.MucTonToiThieu),
            _ => filtered
        };

        var categories = await _db.DanhMucs
            .Where(c => c.HoatDong)
            .OrderBy(c => c.ThuTuHienThi)
            .Select(c => new CategoryOptionDto { MaDanhMuc = c.MaDanhMuc, TenDanhMuc = c.TenDanhMuc })
            .ToListAsync();

        return Ok(new InventoryListResponseDto
        {
            Items = filtered.Select(WarehouseMapper.MapInventory).ToList(),
            Categories = categories,
            WarehouseName = staff?.Kho?.TenKho ?? "Kho Đà Nẵng",
            TotalSku = all.Count,
            TotalUnits = all.Sum(t => t.SoLuongTon),
            LowStockCount = all.Count(t => t.SoLuongKhaDung <= t.MucTonToiThieu),
            OutOfStockCount = all.Count(t => t.SoLuongKhaDung <= 0)
        });
    }

    [HttpPost("adjust")]
    public async Task<ActionResult<ApiResultDto>> AdjustStock([FromBody] AdjustStockRequestDto request)
    {
        var userId = AuthService.GetCurrentUserId(User)
            ?? await _db.NhanVienKhos.Select(n => (int?)n.MaNguoiDung).FirstOrDefaultAsync();
        var tk = await _db.TonKhos
            .Include(t => t.SanPham)
            .FirstOrDefaultAsync(t => t.MaKho == request.MaKho && t.MaSanPham == request.MaSanPham);

        if (tk == null)
            return NotFound(new ApiResultDto { Ok = false, Message = "Không tìm thấy bản ghi tồn kho." });

        if (request.NewQuantity < tk.SoLuongGiuCho)
            return BadRequest(new ApiResultDto
            {
                Ok = false,
                Message = $"Số lượng thực tế ({request.NewQuantity}) không thể nhỏ hơn số lượng đang giữ chỗ ({tk.SoLuongGiuCho})."
            });

        int delta = request.NewQuantity - tk.SoLuongTon;
        if (delta == 0)
            return Ok(new ApiResultDto { Ok = true, Message = $"Sản phẩm \"{tk.SanPham?.TenSanPham}\" khớp tồn kho hệ thống ({tk.SoLuongTon})." });

        tk.SoLuongTon = request.NewQuantity;
        tk.NgayCapNhat = DateTime.Now;
        _db.LichSuTonKhos.Add(new LichSuTonKho
        {
            MaKho = request.MaKho,
            MaSanPham = request.MaSanPham,
            LoaiGiaoDich = "ADJUST",
            SoLuongThayDoi = delta,
            LoaiThamChieu = "STOCKTAKE",
            NguoiTao = userId,
            GhiChu = string.IsNullOrWhiteSpace(request.GhiChu)
                ? $"Kiểm kê điều chỉnh tồn kho ({(delta > 0 ? "+" : "")}{delta})"
                : request.GhiChu.Trim(),
            NgayTao = DateTime.Now
        });
        await _db.SaveChangesAsync();

        return Ok(new ApiResultDto
        {
            Ok = true,
            Message = $"Đã cập nhật tồn kho \"{tk.SanPham?.TenSanPham}\" thành {request.NewQuantity} ({(delta > 0 ? "+" : "")}{delta})."
        });
    }
}
