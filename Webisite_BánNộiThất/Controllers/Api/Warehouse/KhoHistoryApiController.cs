using Website_BánNộiThất.Data;
using Website_BánNộiThất.Helpers;
using Website_BánNộiThất.Models.Api.Kho;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Controllers.Api.Kho;

[ApiController]
[Route("api/warehouse/history")]
public class KhoHistoryApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;

    public KhoHistoryApiController(FurniturioDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<HistoryListResponseDto>> GetHistory(
        [FromQuery] string? search = null,
        [FromQuery] string? type = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var query = _db.LichSuTonKhos
            .Include(l => l.Kho)
            .Include(l => l.SanPham)
            .Include(l => l.NguoiTaoNavigation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(l => l.LoaiGiaoDich == type);

        if (fromDate.HasValue)
            query = query.Where(l => l.NgayTao >= fromDate.Value.Date);

        if (toDate.HasValue)
        {
            var end = toDate.Value.Date.AddDays(1);
            query = query.Where(l => l.NgayTao < end);
        }

        var records = await query.OrderByDescending(l => l.NgayTao).Take(300).ToListAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            records = records.Where(l =>
                (l.SanPham != null && (l.SanPham.TenSanPham.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                                       l.SanPham.MaSKU.Contains(term, StringComparison.OrdinalIgnoreCase))) ||
                (l.GhiChu != null && l.GhiChu.Contains(term, StringComparison.OrdinalIgnoreCase))).ToList();
        }

        return Ok(new HistoryListResponseDto
        {
            Records = records.Select(WarehouseMapper.MapHistory).ToList(),
            TotalReceiptUnits = records.Where(r => r.LoaiGiaoDich == "RECEIPT").Sum(r => r.SoLuongThayDoi),
            TotalIssueUnits = records.Where(r => r.LoaiGiaoDich == "ISSUE").Sum(r => Math.Abs(r.SoLuongThayDoi)),
            TotalAdjustCount = records.Count(r => r.LoaiGiaoDich == "ADJUST" || r.LoaiGiaoDich == "RETURN")
        });
    }
}
