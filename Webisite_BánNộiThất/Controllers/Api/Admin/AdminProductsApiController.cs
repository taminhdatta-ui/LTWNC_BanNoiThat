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
/// RESTful API quản lý sản phẩm dành cho Quản trị viên.
/// </summary>
[ApiController]
[Route("api/admin/products")]
[Authorize(Roles = "QuanTri")]
[Produces("application/json")]
public class AdminProductsApiController : ControllerBase
{
    private readonly QuanLyNoiThatContext _context;

    public AdminProductsApiController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Danh sách sản phẩm quản trị (lọc theo từ khóa, danh mục, trạng thái, phân trang).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AdminProductDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] byte? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _context.SanPhams
            .AsNoTracking()
            .Include(x => x.MaDanhMucNavigation)
            .Include(x => x.MaNhaCungCapNavigation)
            .Include(x => x.HinhAnhSanPhams)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.TenSanPham.Contains(term) || x.MaSku.Contains(term) || x.DuongDan.Contains(term));
        }

        if (categoryId.HasValue) query = query.Where(x => x.MaDanhMuc == categoryId.Value);
        if (status.HasValue) query = query.Where(x => x.TrangThai == status.Value);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.MaSanPham).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var result = new PagedResult<AdminProductDto>
        {
            Items = items.Select(MapDto).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
        return Ok(ApiResponse<PagedResult<AdminProductDto>>.Ok(result, "Lấy danh sách sản phẩm thành công."));
    }

    /// <summary>
    /// Chi tiết sản phẩm quản trị.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<AdminProductDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _context.SanPhams
            .AsNoTracking()
            .Include(x => x.MaDanhMucNavigation)
            .Include(x => x.MaNhaCungCapNavigation)
            .Include(x => x.HinhAnhSanPhams)
            .FirstOrDefaultAsync(x => x.MaSanPham == id);

        if (item == null)
            return NotFound(ApiResponse<object>.Fail("Không tìm thấy sản phẩm."));

        return Ok(ApiResponse<AdminProductDto>.Ok(MapDto(item), "Lấy chi tiết sản phẩm thành công."));
    }

    /// <summary>
    /// Tạo sản phẩm mới.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<AdminProductDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] AdminUpsertProductRequest request)
    {
        var sku = request.MaSku.Trim().ToUpperInvariant();
        if (await _context.SanPhams.AnyAsync(x => x.MaSku == sku))
            return Conflict(ApiResponse<object>.Fail($"Mã SKU '{sku}' đã tồn tại."));

        if (!await _context.DanhMucs.AnyAsync(x => x.MaDanhMuc == request.MaDanhMuc))
            return BadRequest(ApiResponse<object>.Fail("Danh mục không tồn tại."));

        var slug = SlugHelper.GenerateSlug(string.IsNullOrWhiteSpace(request.DuongDan) ? request.TenSanPham : request.DuongDan);
        if (await _context.SanPhams.AnyAsync(x => x.DuongDan == slug))
            slug = $"{slug}-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

        var entity = new SanPham
        {
            MaDanhMuc = request.MaDanhMuc,
            MaNhaCungCap = request.MaNhaCungCap,
            MaSku = sku,
            TenSanPham = request.TenSanPham.Trim(),
            DuongDan = slug,
            MoTa = request.MoTa?.Trim(),
            ChatLieu = request.ChatLieu?.Trim(),
            MauSac = request.MauSac?.Trim(),
            ChieuDaiCm = request.ChieuDaiCm,
            ChieuRongCm = request.ChieuRongCm,
            ChieuCaoCm = request.ChieuCaoCm,
            CanNangKg = request.CanNangKg,
            BaoHanhThang = request.BaoHanhThang,
            GiaNhap = request.GiaNhap,
            GiaBan = request.GiaBan,
            PhanTramGiam = request.PhanTramGiam,
            TrangThai = request.TrangThai,
            NgayTao = DateTime.Now
        };

        _context.SanPhams.Add(entity);
        await _context.SaveChangesAsync();

        var created = await _context.SanPhams.AsNoTracking()
            .Include(x => x.MaDanhMucNavigation)
            .Include(x => x.MaNhaCungCapNavigation)
            .Include(x => x.HinhAnhSanPhams)
            .FirstAsync(x => x.MaSanPham == entity.MaSanPham);

        return CreatedAtAction(nameof(GetById), new { id = entity.MaSanPham },
            ApiResponse<AdminProductDto>.Ok(MapDto(created), "Tạo sản phẩm thành công."));
    }

    /// <summary>
    /// Cập nhật sản phẩm.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<AdminProductDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] AdminUpsertProductRequest request)
    {
        var entity = await _context.SanPhams.FirstOrDefaultAsync(x => x.MaSanPham == id);
        if (entity == null)
            return NotFound(ApiResponse<object>.Fail("Không tìm thấy sản phẩm."));

        var sku = request.MaSku.Trim().ToUpperInvariant();
        if (await _context.SanPhams.AnyAsync(x => x.MaSku == sku && x.MaSanPham != id))
            return Conflict(ApiResponse<object>.Fail($"Mã SKU '{sku}' đã tồn tại."));

        var slug = SlugHelper.GenerateSlug(string.IsNullOrWhiteSpace(request.DuongDan) ? request.TenSanPham : request.DuongDan);
        if (await _context.SanPhams.AnyAsync(x => x.DuongDan == slug && x.MaSanPham != id))
            return Conflict(ApiResponse<object>.Fail($"Đường dẫn '{slug}' đã tồn tại."));

        entity.MaDanhMuc = request.MaDanhMuc;
        entity.MaNhaCungCap = request.MaNhaCungCap;
        entity.MaSku = sku;
        entity.TenSanPham = request.TenSanPham.Trim();
        entity.DuongDan = slug;
        entity.MoTa = request.MoTa?.Trim();
        entity.ChatLieu = request.ChatLieu?.Trim();
        entity.MauSac = request.MauSac?.Trim();
        entity.ChieuDaiCm = request.ChieuDaiCm;
        entity.ChieuRongCm = request.ChieuRongCm;
        entity.ChieuCaoCm = request.ChieuCaoCm;
        entity.CanNangKg = request.CanNangKg;
        entity.BaoHanhThang = request.BaoHanhThang;
        entity.GiaNhap = request.GiaNhap;
        entity.GiaBan = request.GiaBan;
        entity.PhanTramGiam = request.PhanTramGiam;
        entity.TrangThai = request.TrangThai;
        entity.NgayCapNhat = DateTime.Now;

        await _context.SaveChangesAsync();

        var updated = await _context.SanPhams.AsNoTracking()
            .Include(x => x.MaDanhMucNavigation)
            .Include(x => x.MaNhaCungCapNavigation)
            .Include(x => x.HinhAnhSanPhams)
            .FirstAsync(x => x.MaSanPham == id);

        return Ok(ApiResponse<AdminProductDto>.Ok(MapDto(updated), "Cập nhật sản phẩm thành công."));
    }

    /// <summary>
    /// Xóa sản phẩm (hoặc báo xung đột nếu đang có dữ liệu đơn hàng/tồn kho).
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _context.SanPhams.FindAsync(id);
        if (entity == null)
            return NotFound(ApiResponse<object>.Fail("Không tìm thấy sản phẩm."));

        _context.SanPhams.Remove(entity);
        try
        {
            await _context.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok(new { id }, "Xóa sản phẩm thành công."));
        }
        catch (DbUpdateException ex)
        {
            return Conflict(ApiResponse<object>.Fail(DbExceptionHelper.GetFriendlyMessage(ex)));
        }
    }

    private static AdminProductDto MapDto(SanPham p) => new()
    {
        MaSanPham = p.MaSanPham,
        MaDanhMuc = p.MaDanhMuc,
        TenDanhMuc = p.MaDanhMucNavigation?.TenDanhMuc ?? "",
        MaNhaCungCap = p.MaNhaCungCap,
        TenNhaCungCap = p.MaNhaCungCapNavigation?.TenNhaCungCap,
        MaSku = p.MaSku,
        TenSanPham = p.TenSanPham,
        DuongDan = p.DuongDan,
        MoTa = p.MoTa,
        ChatLieu = p.ChatLieu,
        MauSac = p.MauSac,
        ChieuDaiCm = p.ChieuDaiCm,
        ChieuRongCm = p.ChieuRongCm,
        ChieuCaoCm = p.ChieuCaoCm,
        CanNangKg = p.CanNangKg,
        BaoHanhThang = p.BaoHanhThang,
        GiaNhap = p.GiaNhap,
        GiaBan = p.GiaBan,
        PhanTramGiam = p.PhanTramGiam,
        GiaBanCuoi = p.GiaBanCuoi ?? p.GiaBan,
        TrangThai = p.TrangThai,
        AnhChinh = p.HinhAnhSanPhams.FirstOrDefault(h => h.LaAnhChinh)?.DuongDanAnh
            ?? p.HinhAnhSanPhams.FirstOrDefault()?.DuongDanAnh
            ?? "/images/products/placeholder.svg"
    };
}
