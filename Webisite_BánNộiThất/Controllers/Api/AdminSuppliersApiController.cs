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
/// RESTful API quản lý nhà cung cấp dành cho Quản trị viên.
/// </summary>
[ApiController]
[Route("api/admin/suppliers")]
[Authorize(Roles = "QuanTri")]
[Produces("application/json")]
public class AdminSuppliersApiController : ControllerBase
{
    private readonly QuanLyNoiThatContext _context;

    public AdminSuppliersApiController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search = null)
    {
        var query = _context.NhaCungCaps.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.TenNhaCungCap.Contains(term) || (x.Email != null && x.Email.Contains(term)));
        }

        var items = await query.OrderBy(x => x.TenNhaCungCap)
            .Select(x => new AdminSupplierDto
            {
                MaNhaCungCap = x.MaNhaCungCap,
                TenNhaCungCap = x.TenNhaCungCap,
                NguoiLienHe = x.NguoiLienHe,
                SoDienThoai = x.SoDienThoai,
                Email = x.Email,
                DiaChi = x.DiaChi,
                HoatDong = x.HoatDong
            })
            .ToListAsync();

        return Ok(ApiResponse<List<AdminSupplierDto>>.Ok(items, "Lấy danh sách nhà cung cấp thành công."));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var x = await _context.NhaCungCaps.AsNoTracking().FirstOrDefaultAsync(s => s.MaNhaCungCap == id);
        if (x == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy nhà cung cấp."));

        return Ok(ApiResponse<AdminSupplierDto>.Ok(new AdminSupplierDto
        {
            MaNhaCungCap = x.MaNhaCungCap,
            TenNhaCungCap = x.TenNhaCungCap,
            NguoiLienHe = x.NguoiLienHe,
            SoDienThoai = x.SoDienThoai,
            Email = x.Email,
            DiaChi = x.DiaChi,
            HoatDong = x.HoatDong
        }, "Lấy chi tiết nhà cung cấp thành công."));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AdminUpsertSupplierRequest request)
    {
        var entity = new NhaCungCap
        {
            TenNhaCungCap = request.TenNhaCungCap.Trim(),
            NguoiLienHe = request.NguoiLienHe?.Trim(),
            SoDienThoai = request.SoDienThoai?.Trim(),
            Email = request.Email?.Trim(),
            DiaChi = request.DiaChi?.Trim(),
            HoatDong = request.HoatDong
        };

        _context.NhaCungCaps.Add(entity);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = entity.MaNhaCungCap },
            ApiResponse<AdminSupplierDto>.Ok(new AdminSupplierDto
            {
                MaNhaCungCap = entity.MaNhaCungCap,
                TenNhaCungCap = entity.TenNhaCungCap,
                NguoiLienHe = entity.NguoiLienHe,
                SoDienThoai = entity.SoDienThoai,
                Email = entity.Email,
                DiaChi = entity.DiaChi,
                HoatDong = entity.HoatDong
            }, "Tạo nhà cung cấp thành công."));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] AdminUpsertSupplierRequest request)
    {
        var entity = await _context.NhaCungCaps.FindAsync(id);
        if (entity == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy nhà cung cấp."));

        entity.TenNhaCungCap = request.TenNhaCungCap.Trim();
        entity.NguoiLienHe = request.NguoiLienHe?.Trim();
        entity.SoDienThoai = request.SoDienThoai?.Trim();
        entity.Email = request.Email?.Trim();
        entity.DiaChi = request.DiaChi?.Trim();
        entity.HoatDong = request.HoatDong;

        await _context.SaveChangesAsync();
        return Ok(ApiResponse<AdminSupplierDto>.Ok(new AdminSupplierDto
        {
            MaNhaCungCap = entity.MaNhaCungCap,
            TenNhaCungCap = entity.TenNhaCungCap,
            NguoiLienHe = entity.NguoiLienHe,
            SoDienThoai = entity.SoDienThoai,
            Email = entity.Email,
            DiaChi = entity.DiaChi,
            HoatDong = entity.HoatDong
        }, "Cập nhật nhà cung cấp thành công."));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _context.NhaCungCaps.FindAsync(id);
        if (entity == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy nhà cung cấp."));

        _context.NhaCungCaps.Remove(entity);
        try
        {
            await _context.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok(new { id }, "Xóa nhà cung cấp thành công."));
        }
        catch (DbUpdateException ex)
        {
            return Conflict(ApiResponse<object>.Fail(DbExceptionHelper.GetFriendlyMessage(ex)));
        }
    }
}
