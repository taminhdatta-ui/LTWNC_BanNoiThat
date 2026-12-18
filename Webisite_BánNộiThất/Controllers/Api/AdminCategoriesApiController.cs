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
/// RESTful API quản lý danh mục sản phẩm dành cho Quản trị viên.
/// </summary>
[ApiController]
[Route("api/admin/categories")]
[Authorize(Roles = "QuanTri")]
[Produces("application/json")]
public class AdminCategoriesApiController : ControllerBase
{
    private readonly QuanLyNoiThatContext _context;

    public AdminCategoriesApiController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var list = await _context.DanhMucs
            .AsNoTracking()
            .Include(x => x.SanPhams)
            .OrderBy(x => x.ThuTuHienThi)
            .ThenBy(x => x.MaDanhMuc)
            .Select(x => new AdminCategoryDto
            {
                MaDanhMuc = x.MaDanhMuc,
                MaDanhMucCha = x.MaDanhMucCha,
                TenDanhMuc = x.TenDanhMuc,
                DuongDan = x.DuongDan,
                MoTa = x.MoTa,
                DuongDanAnh = x.DuongDanAnh,
                ThuTuHienThi = x.ThuTuHienThi,
                HoatDong = x.HoatDong,
                SoSanPham = x.SanPhams.Count
            })
            .ToListAsync();

        return Ok(ApiResponse<List<AdminCategoryDto>>.Ok(list, "Lấy danh sách danh mục thành công."));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var x = await _context.DanhMucs.AsNoTracking().Include(c => c.SanPhams).FirstOrDefaultAsync(c => c.MaDanhMuc == id);
        if (x == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy danh mục."));

        return Ok(ApiResponse<AdminCategoryDto>.Ok(new AdminCategoryDto
        {
            MaDanhMuc = x.MaDanhMuc,
            MaDanhMucCha = x.MaDanhMucCha,
            TenDanhMuc = x.TenDanhMuc,
            DuongDan = x.DuongDan,
            MoTa = x.MoTa,
            DuongDanAnh = x.DuongDanAnh,
            ThuTuHienThi = x.ThuTuHienThi,
            HoatDong = x.HoatDong,
            SoSanPham = x.SanPhams.Count
        }, "Lấy chi tiết danh mục thành công."));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AdminUpsertCategoryRequest request)
    {
        var slug = SlugHelper.GenerateSlug(string.IsNullOrWhiteSpace(request.DuongDan) ? request.TenDanhMuc : request.DuongDan);
        if (await _context.DanhMucs.AnyAsync(x => x.DuongDan == slug))
            return Conflict(ApiResponse<object>.Fail($"Đường dẫn '{slug}' đã tồn tại."));

        var entity = new DanhMuc
        {
            MaDanhMucCha = request.MaDanhMucCha,
            TenDanhMuc = request.TenDanhMuc.Trim(),
            DuongDan = slug,
            MoTa = request.MoTa?.Trim(),
            DuongDanAnh = request.DuongDanAnh?.Trim(),
            ThuTuHienThi = request.ThuTuHienThi,
            HoatDong = request.HoatDong
        };

        _context.DanhMucs.Add(entity);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = entity.MaDanhMuc },
            ApiResponse<AdminCategoryDto>.Ok(new AdminCategoryDto
            {
                MaDanhMuc = entity.MaDanhMuc,
                MaDanhMucCha = entity.MaDanhMucCha,
                TenDanhMuc = entity.TenDanhMuc,
                DuongDan = entity.DuongDan,
                MoTa = entity.MoTa,
                DuongDanAnh = entity.DuongDanAnh,
                ThuTuHienThi = entity.ThuTuHienThi,
                HoatDong = entity.HoatDong,
                SoSanPham = 0
            }, "Tạo danh mục thành công."));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] AdminUpsertCategoryRequest request)
    {
        var entity = await _context.DanhMucs.Include(c => c.SanPhams).FirstOrDefaultAsync(x => x.MaDanhMuc == id);
        if (entity == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy danh mục."));

        var slug = SlugHelper.GenerateSlug(string.IsNullOrWhiteSpace(request.DuongDan) ? request.TenDanhMuc : request.DuongDan);
        if (await _context.DanhMucs.AnyAsync(x => x.DuongDan == slug && x.MaDanhMuc != id))
            return Conflict(ApiResponse<object>.Fail($"Đường dẫn '{slug}' đã tồn tại."));

        entity.MaDanhMucCha = request.MaDanhMucCha == id ? null : request.MaDanhMucCha;
        entity.TenDanhMuc = request.TenDanhMuc.Trim();
        entity.DuongDan = slug;
        entity.MoTa = request.MoTa?.Trim();
        entity.DuongDanAnh = request.DuongDanAnh?.Trim();
        entity.ThuTuHienThi = request.ThuTuHienThi;
        entity.HoatDong = request.HoatDong;

        await _context.SaveChangesAsync();
        return Ok(ApiResponse<AdminCategoryDto>.Ok(new AdminCategoryDto
        {
            MaDanhMuc = entity.MaDanhMuc,
            MaDanhMucCha = entity.MaDanhMucCha,
            TenDanhMuc = entity.TenDanhMuc,
            DuongDan = entity.DuongDan,
            MoTa = entity.MoTa,
            DuongDanAnh = entity.DuongDanAnh,
            ThuTuHienThi = entity.ThuTuHienThi,
            HoatDong = entity.HoatDong,
            SoSanPham = entity.SanPhams.Count
        }, "Cập nhật danh mục thành công."));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _context.DanhMucs.FindAsync(id);
        if (entity == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy danh mục."));

        _context.DanhMucs.Remove(entity);
        try
        {
            await _context.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok(new { id }, "Xóa danh mục thành công."));
        }
        catch (DbUpdateException ex)
        {
            return Conflict(ApiResponse<object>.Fail(DbExceptionHelper.GetFriendlyMessage(ex)));
        }
    }
}
