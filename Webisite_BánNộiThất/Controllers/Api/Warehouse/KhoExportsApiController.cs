using Website_BánNộiThất.Data;
using Website_BánNộiThất.Helpers;
using Website_BánNộiThất.Models.Api.Kho;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Controllers.Api.Kho;

[ApiController]
[Route("api/warehouse/exports")]
public class KhoExportsApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;

    public KhoExportsApiController(FurniturioDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<ExportsListResponseDto>> GetExports([FromQuery] string? status = null, [FromQuery] string? search = null)
    {
        var awaiting = await _db.DonHangs
            .Include(o => o.ChiTiets).ThenInclude(c => c.SanPham!).ThenInclude(p => p.HinhAnhs)
            .Include(o => o.PhieuXuatKho)
            .Where(o => o.TrangThaiDon == 1 || o.TrangThaiDon == 2)
            .OrderBy(o => o.NgayTao)
            .ToListAsync();

        var issuesQuery = _db.PhieuXuatKhos
            .Include(p => p.DonHang)
            .Include(p => p.Kho)
            .Include(p => p.NguoiTaoNavigation!).ThenInclude(n => n.NguoiDung)
            .Include(p => p.ChiTiets).ThenInclude(c => c.SanPham)
            .AsQueryable();

        if (byte.TryParse(status, out var st))
            issuesQuery = issuesQuery.Where(p => p.TrangThai == st);

        var issues = await issuesQuery.OrderByDescending(p => p.NgayTao).ToListAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            issues = issues.Where(p =>
                p.SoPhieuXuat.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (p.DonHang != null && (
                    p.DonHang.SoDonHang.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    p.DonHang.TenNguoiNhan.Contains(term, StringComparison.OrdinalIgnoreCase)))).ToList();
        }

        return Ok(new ExportsListResponseDto
        {
            Issues = issues.Select(WarehouseMapper.MapExport).ToList(),
            OrdersAwaitingExport = awaiting.Select(WarehouseMapper.MapOrder).ToList()
        });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ExportSlipDto>> GetExportDetail(int id)
    {
        var issue = await _db.PhieuXuatKhos
            .Include(p => p.DonHang)
            .Include(p => p.Kho)
            .Include(p => p.NguoiTaoNavigation!).ThenInclude(n => n.NguoiDung)
            .Include(p => p.ChiTiets).ThenInclude(c => c.SanPham)
            .FirstOrDefaultAsync(p => p.MaPhieuXuat == id);

        if (issue == null)
            return NotFound(new ApiResultDto { Ok = false, Message = "Không tìm thấy phiếu xuất kho." });

        return Ok(WarehouseMapper.MapExport(issue));
    }
}
