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
[Route("api/warehouse/defects")]
public class KhoDefectsApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;

    public KhoDefectsApiController(FurniturioDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<DefectsListResponseDto>> GetDefects([FromQuery] string? status = null)
    {
        var userId = AuthService.GetCurrentUserId(User);
        var staff = userId.HasValue
            ? await _db.NhanVienKhos.FirstOrDefaultAsync(n => n.MaNguoiDung == userId.Value)
            : null;
        staff ??= await _db.NhanVienKhos.FirstOrDefaultAsync();

        var defectLogs = await _db.LichSuTonKhos
            .Include(l => l.SanPham!).ThenInclude(p => p.HinhAnhs)
            .Include(l => l.NguoiTaoNavigation)
            .Where(l =>
                (l.LoaiThamChieu != null && l.LoaiThamChieu.StartsWith("DEFECT")) ||
                (l.GhiChu != null && (l.GhiChu.Contains("[Hàng lỗi]") || l.GhiChu.Contains("lỗi") || l.GhiChu.Contains("hỏng"))))
            .OrderByDescending(l => l.NgayTao)
            .ToListAsync();

        var rows = defectLogs.Select(WarehouseMapper.ParseDefectRow).ToList();
        int pendingCount = rows.Count(r => !r.DaHoanTat);
        int resolvedCount = rows.Count(r => r.DaHoanTat);

        IEnumerable<DefectRowDto> filtered = status switch
        {
            "pending" => rows.Where(r => !r.DaHoanTat),
            "done" => rows.Where(r => r.DaHoanTat),
            _ => rows
        };

        var inventoryQuery = _db.TonKhos
            .Include(t => t.Kho)
            .Include(t => t.SanPham!).ThenInclude(p => p.DanhMuc)
            .Include(t => t.SanPham!).ThenInclude(p => p.HinhAnhs)
            .AsQueryable();

        if (staff != null)
            inventoryQuery = inventoryQuery.Where(t => t.MaKho == staff.MaKho);

        var invItems = await inventoryQuery.OrderBy(t => t.SanPham!.TenSanPham).ToListAsync();

        return Ok(new DefectsListResponseDto
        {
            Defects = filtered.ToList(),
            InventoryItems = invItems.Select(WarehouseMapper.MapInventory).ToList(),
            PendingCount = pendingCount,
            ResolvedCount = resolvedCount
        });
    }

    [HttpPost]
    public async Task<ActionResult<ApiResultDto>> ReportDefect([FromBody] ReportDefectRequestDto request)
    {
        var currentUserId = AuthService.GetCurrentUserId(User);
        var staff = currentUserId.HasValue
            ? await _db.NhanVienKhos.FirstOrDefaultAsync(n => n.MaNguoiDung == currentUserId.Value)
            : null;
        staff ??= await _db.NhanVienKhos.FirstOrDefaultAsync();

        if (staff == null)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Chưa có hồ sơ nhân viên kho." });

        var userId = currentUserId ?? staff.MaNguoiDung;

        if (request.SoLuong <= 0)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Số lượng hàng lỗi / hỏng phải lớn hơn 0." });

        var tk = await _db.TonKhos
            .Include(t => t.SanPham)
            .FirstOrDefaultAsync(t => t.MaKho == staff.MaKho && t.MaSanPham == request.MaSanPham);

        if (tk == null || tk.SoLuongKhaDung < request.SoLuong)
            return BadRequest(new ApiResultDto
            {
                Ok = false,
                Message = $"Không đủ tồn kho khả dụng (hiện khả dụng: {tk?.SoLuongKhaDung ?? 0}) để xuất hàng lỗi."
            });

        var noteText = $"[Hàng lỗi] Lý do: {request.LyDo} | Xử lý: {request.HuongXuLy}";
        if (!string.IsNullOrWhiteSpace(request.GhiChu))
            noteText += $" | {request.GhiChu.Trim()}";
        if (noteText.Length > 300)
            noteText = noteText[..300];

        tk.SoLuongTon -= request.SoLuong;
        tk.NgayCapNhat = DateTime.Now;

        _db.LichSuTonKhos.Add(new LichSuTonKho
        {
            MaKho = staff.MaKho,
            MaSanPham = request.MaSanPham,
            LoaiGiaoDich = "ADJUST",
            SoLuongThayDoi = -request.SoLuong,
            LoaiThamChieu = "DEFECT_PENDING",
            NguoiTao = userId,
            GhiChu = noteText,
            NgayTao = DateTime.Now
        });

        await _db.SaveChangesAsync();
        return Ok(new ApiResultDto
        {
            Ok = true,
            Message = $"Đã ghi nhận {request.SoLuong} sản phẩm \"{tk.SanPham?.TenSanPham}\" lỗi/hỏng và trừ khỏi tồn khả dụng."
        });
    }

    [HttpPost("{id:long}/resolve")]
    public async Task<ActionResult<ApiResultDto>> ResolveDefect(long id, [FromBody] ResolveDefectRequestDto? request)
    {
        var userId = AuthService.GetCurrentUserId(User)
            ?? await _db.NhanVienKhos.Select(n => (int?)n.MaNguoiDung).FirstOrDefaultAsync();
        var log = await _db.LichSuTonKhos
            .Include(l => l.SanPham)
            .FirstOrDefaultAsync(l => l.MaGiaoDichKho == id);

        if (log == null)
            return NotFound(new ApiResultDto { Ok = false, Message = "Không tìm thấy phiếu ghi nhận hàng lỗi." });

        bool nhapLaiKho = request?.NhapLaiKho ?? false;
        log.LoaiThamChieu = "DEFECT_DONE";

        if (nhapLaiKho)
        {
            int qty = Math.Abs(log.SoLuongThayDoi);
            var tk = await _db.TonKhos.FirstOrDefaultAsync(t => t.MaKho == log.MaKho && t.MaSanPham == log.MaSanPham);
            if (tk != null && qty > 0)
            {
                tk.SoLuongTon += qty;
                tk.NgayCapNhat = DateTime.Now;
                _db.LichSuTonKhos.Add(new LichSuTonKho
                {
                    MaKho = log.MaKho,
                    MaSanPham = log.MaSanPham,
                    LoaiGiaoDich = "RETURN",
                    SoLuongThayDoi = qty,
                    LoaiThamChieu = "DEFECT_RECOVERED",
                    NguoiTao = userId,
                    GhiChu = $"Nhập lại kho sau xử lý hàng lỗi LH-{log.MaGiaoDichKho}",
                    NgayTao = DateTime.Now
                });
            }
        }

        await _db.SaveChangesAsync();
        return Ok(new ApiResultDto
        {
            Ok = true,
            Message = nhapLaiKho
                ? $"Đã hoàn tất xử lý LH-{log.MaGiaoDichKho} và nhập lại kho."
                : $"Đã đánh dấu hoàn tất xử lý hàng lỗi LH-{log.MaGiaoDichKho}."
        });
    }
}
