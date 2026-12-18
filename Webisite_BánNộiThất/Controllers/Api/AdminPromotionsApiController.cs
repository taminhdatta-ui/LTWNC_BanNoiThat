using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Areas.Admin.Helpers;
using Website_BánNộiThất.Areas.Admin.Models.Entities;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Models.Api.Admin;

namespace Website_BánNộiThất.Controllers.Api.Admin;

/// <summary>
/// RESTful API quản lý khuyến mãi dành cho Quản trị viên.
/// </summary>
[ApiController]
[Route("api/admin/promotions")]
[Authorize(Roles = "QuanTri")]
[Produces("application/json")]
public class AdminPromotionsApiController : ControllerBase
{
    private readonly QuanLyNoiThatContext _context;

    public AdminPromotionsApiController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search = null)
    {
        var query = _context.KhuyenMais.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.MaCode.Contains(term) || (x.MoTa != null && x.MoTa.Contains(term)));
        }

        var items = await query.OrderByDescending(x => x.MaKhuyenMai)
            .Select(x => new AdminPromotionDto
            {
                MaKhuyenMai = x.MaKhuyenMai,
                MaCode = x.MaCode,
                MoTa = x.MoTa,
                LoaiGiam = x.LoaiGiam,
                GiaTriGiam = x.GiaTriGiam,
                GiamToiDa = x.GiamToiDa,
                DonToiThieu = x.DonToiThieu,
                NgayBatDau = x.NgayBatDau,
                NgayKetThuc = x.NgayKetThuc,
                GioiHanSuDung = x.GioiHanSuDung,
                DaSuDung = x.DaSuDung,
                HoatDong = x.HoatDong
            })
            .ToListAsync();

        return Ok(ApiResponse<List<AdminPromotionDto>>.Ok(items, "Lấy danh sách khuyến mãi thành công."));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var x = await _context.KhuyenMais.AsNoTracking().FirstOrDefaultAsync(k => k.MaKhuyenMai == id);
        if (x == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy khuyến mãi."));

        return Ok(ApiResponse<AdminPromotionDto>.Ok(MapDto(x), "Lấy chi tiết khuyến mãi thành công."));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AdminUpsertPromotionRequest request)
    {
        var code = request.MaCode.Trim().ToUpperInvariant();
        if (await _context.KhuyenMais.AnyAsync(x => x.MaCode == code))
            return Conflict(ApiResponse<object>.Fail($"Mã khuyến mãi '{code}' đã tồn tại."));

        if (request.NgayKetThuc <= request.NgayBatDau)
            return BadRequest(ApiResponse<object>.Fail("Ngày kết thúc phải sau ngày bắt đầu."));

        if (request.LoaiGiam == "PERCENT" && request.GiaTriGiam > 100)
            return BadRequest(ApiResponse<object>.Fail("Phần trăm giảm không được vượt quá 100%."));

        var entity = new KhuyenMai
        {
            MaCode = code,
            MoTa = request.MoTa?.Trim(),
            LoaiGiam = request.LoaiGiam,
            GiaTriGiam = request.GiaTriGiam,
            GiamToiDa = request.LoaiGiam == "PERCENT" ? request.GiamToiDa : null,
            DonToiThieu = request.DonToiThieu,
            NgayBatDau = request.NgayBatDau,
            NgayKetThuc = request.NgayKetThuc,
            GioiHanSuDung = request.GioiHanSuDung,
            DaSuDung = 0,
            HoatDong = request.HoatDong
        };

        _context.KhuyenMais.Add(entity);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = entity.MaKhuyenMai },
            ApiResponse<AdminPromotionDto>.Ok(MapDto(entity), "Tạo khuyến mãi thành công."));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] AdminUpsertPromotionRequest request)
    {
        var entity = await _context.KhuyenMais.FindAsync(id);
        if (entity == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy khuyến mãi."));

        var code = request.MaCode.Trim().ToUpperInvariant();
        if (await _context.KhuyenMais.AnyAsync(x => x.MaCode == code && x.MaKhuyenMai != id))
            return Conflict(ApiResponse<object>.Fail($"Mã khuyến mãi '{code}' đã tồn tại."));

        if (request.NgayKetThuc <= request.NgayBatDau)
            return BadRequest(ApiResponse<object>.Fail("Ngày kết thúc phải sau ngày bắt đầu."));

        entity.MaCode = code;
        entity.MoTa = request.MoTa?.Trim();
        entity.LoaiGiam = request.LoaiGiam;
        entity.GiaTriGiam = request.GiaTriGiam;
        entity.GiamToiDa = request.LoaiGiam == "PERCENT" ? request.GiamToiDa : null;
        entity.DonToiThieu = request.DonToiThieu;
        entity.NgayBatDau = request.NgayBatDau;
        entity.NgayKetThuc = request.NgayKetThuc;
        entity.GioiHanSuDung = request.GioiHanSuDung;
        entity.HoatDong = request.HoatDong;

        await _context.SaveChangesAsync();
        return Ok(ApiResponse<AdminPromotionDto>.Ok(MapDto(entity), "Cập nhật khuyến mãi thành công."));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _context.KhuyenMais.FindAsync(id);
        if (entity == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy khuyến mãi."));

        _context.KhuyenMais.Remove(entity);
        try
        {
            await _context.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok(new { id }, "Xóa khuyến mãi thành công."));
        }
        catch (DbUpdateException ex)
        {
            return Conflict(ApiResponse<object>.Fail(DbExceptionHelper.GetFriendlyMessage(ex)));
        }
    }

    private static AdminPromotionDto MapDto(KhuyenMai x) => new()
    {
        MaKhuyenMai = x.MaKhuyenMai,
        MaCode = x.MaCode,
        MoTa = x.MoTa,
        LoaiGiam = x.LoaiGiam,
        GiaTriGiam = x.GiaTriGiam,
        GiamToiDa = x.GiamToiDa,
        DonToiThieu = x.DonToiThieu,
        NgayBatDau = x.NgayBatDau,
        NgayKetThuc = x.NgayKetThuc,
        GioiHanSuDung = x.GioiHanSuDung,
        DaSuDung = x.DaSuDung,
        HoatDong = x.HoatDong
    };
}
