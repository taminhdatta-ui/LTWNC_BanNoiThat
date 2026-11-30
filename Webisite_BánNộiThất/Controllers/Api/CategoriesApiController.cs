using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api;

namespace Website_BánNộiThất.Controllers.Api;

[ApiController]
[Route("api/categories")]
[Produces("application/json")]
public class CategoriesApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;
    private readonly IWebHostEnvironment _env;

    public CategoriesApiController(FurniturioDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    /// <summary>
    /// Lấy danh sách tất cả danh mục đang hoạt động.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<CategoryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var cats = await _db.DanhMucs
            .AsNoTracking()
            .Where(c => c.HoatDong)
            .OrderBy(c => c.ThuTuHienThi)
            .Select(c => new CategoryDto
            {
                MaDanhMuc = c.MaDanhMuc,
                MaDanhMucCha = c.MaDanhMucCha,
                TenDanhMuc = c.TenDanhMuc,
                DuongDan = c.DuongDan,
                MoTa = c.MoTa,
                DuongDanAnh = c.DuongDanAnh,
                ThuTuHienThi = c.ThuTuHienThi,
                SoSanPham = c.SanPhams.Count(p => p.TrangThai == 1)
            })
            .ToListAsync();

        return Ok(ApiResponse<List<CategoryDto>>.Ok(cats, "Lấy danh sách danh mục thành công."));
    }

    /// <summary>
    /// Lấy chi tiết một danh mục theo ID.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var cat = await _db.DanhMucs
            .AsNoTracking()
            .Where(c => c.MaDanhMuc == id && c.HoatDong)
            .Select(c => new CategoryDto
            {
                MaDanhMuc = c.MaDanhMuc,
                MaDanhMucCha = c.MaDanhMucCha,
                TenDanhMuc = c.TenDanhMuc,
                DuongDan = c.DuongDan,
                MoTa = c.MoTa,
                DuongDanAnh = c.DuongDanAnh,
                ThuTuHienThi = c.ThuTuHienThi,
                SoSanPham = c.SanPhams.Count(p => p.TrangThai == 1)
            })
            .FirstOrDefaultAsync();

        if (cat == null)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy danh mục với mã {id}."));

        return Ok(ApiResponse<CategoryDto>.Ok(cat, "Lấy chi tiết danh mục thành công."));
    }

    /// <summary>
    /// Lấy danh sách sản phẩm thuộc một danh mục.
    /// </summary>
    [HttpGet("{id:int}/products")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ProductSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCategoryProducts(
        int id,
        [FromQuery] string? sort = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12)
    {
        var exists = await _db.DanhMucs.AsNoTracking().AnyAsync(c => c.MaDanhMuc == id && c.HoatDong);
        if (!exists)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy danh mục với mã {id}."));

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.SanPhams
            .AsNoTracking()
            .Include(p => p.DanhMuc)
            .Include(p => p.HinhAnhs)
            .Include(p => p.DanhGias)
            .Include(p => p.TonKhos)
            .Where(p => p.TrangThai == 1 && p.MaDanhMuc == id);

        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.GiaBanCuoi),
            "price_desc" => query.OrderByDescending(p => p.GiaBanCuoi),
            "discount" => query.OrderByDescending(p => p.PhanTramGiam),
            _ => query.OrderByDescending(p => p.NgayTao)
        };

        var total = await query.CountAsync();
        var entities = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        var result = new PagedResult<ProductSummaryDto>
        {
            Items = entities.Select(p => ProductsApiController.MapSummary(p, _env.WebRootPath)).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };

        return Ok(ApiResponse<PagedResult<ProductSummaryDto>>.Ok(result, "Lấy sản phẩm theo danh mục thành công."));
    }
}
