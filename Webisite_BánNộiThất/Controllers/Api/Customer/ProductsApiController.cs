using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers.Api;

[ApiController]
[Route("api/products")]
[Produces("application/json")]
public class ProductsApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;
    private readonly IWebHostEnvironment _env;

    public ProductsApiController(FurniturioDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    /// <summary>
    /// Lấy danh sách sản phẩm đang kinh doanh (hỗ trợ lọc, sắp xếp và phân trang).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ProductSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProducts(
        [FromQuery] string? keyword = null,
        [FromQuery] string? category = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] bool? sale = null,
        [FromQuery] decimal? minPrice = null,
        [FromQuery] decimal? maxPrice = null,
        [FromQuery] string? sort = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12)
    {
        if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
            return BadRequest(ApiResponse<object>.Fail("minPrice không được lớn hơn maxPrice."));

        var result = await QueryProductsAsync(keyword, category, categoryId, sale == true, minPrice, maxPrice, sort, page, pageSize);
        return Ok(ApiResponse<PagedResult<ProductSummaryDto>>.Ok(result, "Lấy danh sách sản phẩm thành công."));
    }

    /// <summary>
    /// Tìm kiếm sản phẩm theo từ khóa (tên sản phẩm, SKU, chất liệu).
    /// </summary>
    [HttpGet("search")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ProductSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search(
        [FromQuery] string? keyword,
        [FromQuery] string? sort = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12)
    {
        if (string.IsNullOrWhiteSpace(keyword))
            return BadRequest(ApiResponse<object>.Fail("Vui lòng nhập từ khóa tìm kiếm (keyword)."));

        var result = await QueryProductsAsync(keyword, null, null, false, null, null, sort, page, pageSize);
        return Ok(ApiResponse<PagedResult<ProductSummaryDto>>.Ok(result, "Tìm kiếm sản phẩm thành công."));
    }

    /// <summary>
    /// Lấy danh sách sản phẩm theo mã danh mục.
    /// </summary>
    [HttpGet("category/{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ProductSummaryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCategory(
        int id,
        [FromQuery] string? sort = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12)
    {
        var categoryExists = await _db.DanhMucs.AsNoTracking().AnyAsync(c => c.MaDanhMuc == id && c.HoatDong);
        if (!categoryExists)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy danh mục với mã {id}."));

        var result = await QueryProductsAsync(null, null, id, false, null, null, sort, page, pageSize);
        return Ok(ApiResponse<PagedResult<ProductSummaryDto>>.Ok(result, "Lấy sản phẩm theo danh mục thành công."));
    }

    /// <summary>
    /// Lấy thông tin chi tiết sản phẩm (bao gồm gallery ảnh, mô hình 3D nếu có, tồn kho và thống kê đánh giá).
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<ProductDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDetail(int id)
    {
        var product = await _db.SanPhams
            .AsNoTracking()
            .Include(p => p.DanhMuc)
            .Include(p => p.HinhAnhs)
            .Include(p => p.DanhGias)
            .Include(p => p.TonKhos)
            .FirstOrDefaultAsync(p => p.MaSanPham == id && p.TrangThai == 1);

        if (product == null)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy sản phẩm với mã {id}."));

        var visibleReviews = product.DanhGias.Where(r => r.HienThi).ToList();
        var starDist = Enumerable.Range(1, 5)
            .ToDictionary(s => s, s => visibleReviews.Count(r => r.SoSao == s));

        var dto = new ProductDetailDto
        {
            MaSanPham = product.MaSanPham,
            MaSKU = product.MaSKU,
            TenSanPham = product.TenSanPham,
            DuongDan = product.DuongDan,
            MaDanhMuc = product.MaDanhMuc,
            TenDanhMuc = product.DanhMuc?.TenDanhMuc ?? string.Empty,
            MoTa = product.MoTa,
            ChatLieu = product.ChatLieu,
            MauSac = product.MauSac,
            ChieuDaiCm = product.ChieuDaiCm,
            ChieuRongCm = product.ChieuRongCm,
            ChieuCaoCm = product.ChieuCaoCm,
            CanNangKg = product.CanNangKg,
            BaoHanhThang = product.BaoHanhThang,
            GiaBan = product.GiaBan,
            PhanTramGiam = product.PhanTramGiam,
            GiaBanCuoi = product.GiaBanCuoi,
            AnhChinh = ProductImageHelper.GetMainImage(product, _env.WebRootPath),
            GalleryImages = ProductImageHelper.GetGalleryImages(product, _env.WebRootPath),
            Model3DUrl = ProductImageHelper.GetModel3DUrl(product, _env.WebRootPath),
            SaoTrungBinh = visibleReviews.Count > 0 ? Math.Round(visibleReviews.Average(r => (double)r.SoSao), 1) : 0.0,
            SoDanhGia = visibleReviews.Count,
            StarDistribution = starDist,
            TongKhaDung = product.TonKhos.Sum(t => t.SoLuongKhaDung)
        };

        return Ok(ApiResponse<ProductDetailDto>.Ok(dto, "Lấy chi tiết sản phẩm thành công."));
    }

    /// <summary>
    /// Lấy danh sách đánh giá hiển thị và thống kê điểm sao của sản phẩm.
    /// </summary>
    [HttpGet("{id:int}/reviews")]
    [ProducesResponseType(typeof(ApiResponse<ProductReviewsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetReviews(int id)
    {
        var exists = await _db.SanPhams.AsNoTracking().AnyAsync(p => p.MaSanPham == id && p.TrangThai == 1);
        if (!exists)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy sản phẩm với mã {id}."));

        var reviews = await _db.DanhGias
            .AsNoTracking()
            .Include(r => r.KhachHang!).ThenInclude(k => k.NguoiDung)
            .Where(r => r.MaSanPham == id && r.HienThi)
            .OrderByDescending(r => r.NgayTao)
            .ToListAsync();

        var dto = new ProductReviewsDto
        {
            MaSanPham = id,
            SoDanhGia = reviews.Count,
            SaoTrungBinh = reviews.Count > 0 ? Math.Round(reviews.Average(r => (double)r.SoSao), 1) : 0.0,
            StarDistribution = Enumerable.Range(1, 5).ToDictionary(s => s, s => reviews.Count(r => r.SoSao == s)),
            Reviews = reviews.Select(r => new ReviewDto
            {
                MaDanhGia = r.MaDanhGia,
                MaSanPham = r.MaSanPham,
                MaKhachHang = r.MaKhachHang,
                TenKhachHang = r.KhachHang?.NguoiDung?.HoTen ?? "Khách hàng",
                SoSao = r.SoSao,
                BinhLuan = r.BinhLuan,
                NgayTao = r.NgayTao
            }).ToList()
        };

        return Ok(ApiResponse<ProductReviewsDto>.Ok(dto, "Lấy danh sách đánh giá thành công."));
    }

    /// <summary>
    /// Thêm đánh giá mới cho sản phẩm (chỉ Khách hàng đã mua và hoàn tất đơn hàng).
    /// </summary>
    [HttpPost("{id:int}/reviews")]
    [Authorize(Roles = "KhachHang")]
    [ProducesResponseType(typeof(ApiResponse<ReviewDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateReview(int id, [FromBody] UpsertReviewRequest request)
    {
        var userId = AuthService.GetCurrentUserId(User);
        if (!userId.HasValue)
            return Unauthorized(ApiResponse<object>.Fail("Phiên đăng nhập không hợp lệ."));

        var productExists = await _db.SanPhams.AnyAsync(p => p.MaSanPham == id && p.TrangThai == 1);
        if (!productExists)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy sản phẩm với mã {id}."));

        var hasBought = await _db.DonHangs.AnyAsync(o =>
            o.MaKhachHang == userId.Value && o.TrangThaiDon >= 1 && o.TrangThaiDon <= 5 &&
            o.ChiTiets.Any(c => c.MaSanPham == id));
        if (!hasBought)
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse<object>.Fail("Bạn chỉ có thể đánh giá sản phẩm sau khi đơn hàng chứa sản phẩm này đã hoàn tất."));

        var alreadyReviewed = await _db.DanhGias.AnyAsync(r => r.MaSanPham == id && r.MaKhachHang == userId.Value);
        if (alreadyReviewed)
            return Conflict(ApiResponse<object>.Fail("Bạn đã đánh giá sản phẩm này rồi."));

        var trimmed = request.BinhLuan.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return BadRequest(ApiResponse<object>.Fail("Vui lòng nhập nội dung nhận xét."));

        var rv = new DanhGia
        {
            MaSanPham = id,
            MaKhachHang = userId.Value,
            SoSao = request.SoSao,
            BinhLuan = trimmed,
            HienThi = true,
            NgayTao = DateTime.Now
        };
        _db.DanhGias.Add(rv);
        await _db.SaveChangesAsync();

        var user = await _db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(u => u.MaNguoiDung == userId.Value);
        var dto = new ReviewDto
        {
            MaDanhGia = rv.MaDanhGia,
            MaSanPham = rv.MaSanPham,
            MaKhachHang = rv.MaKhachHang,
            TenKhachHang = user?.HoTen ?? "Khách hàng",
            SoSao = rv.SoSao,
            BinhLuan = rv.BinhLuan,
            NgayTao = rv.NgayTao
        };

        return StatusCode(StatusCodes.Status201Created, ApiResponse<ReviewDto>.Ok(dto, "Gửi đánh giá thành công."));
    }

    internal async Task<PagedResult<ProductSummaryDto>> QueryProductsAsync(
        string? keyword,
        string? categorySlug,
        int? categoryId,
        bool onlySale,
        decimal? minPrice,
        decimal? maxPrice,
        string? sort,
        int page,
        int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.SanPhams
            .AsNoTracking()
            .Include(p => p.DanhMuc)
            .Include(p => p.HinhAnhs)
            .Include(p => p.DanhGias)
            .Include(p => p.TonKhos)
            .Where(p => p.TrangThai == 1);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            query = query.Where(p =>
                p.TenSanPham.Contains(term) ||
                p.MaSKU.Contains(term) ||
                (p.ChatLieu != null && p.ChatLieu.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(categorySlug))
            query = query.Where(p => p.DanhMuc != null && p.DanhMuc.DuongDan == categorySlug.Trim());

        if (categoryId.HasValue)
            query = query.Where(p => p.MaDanhMuc == categoryId.Value);

        if (onlySale)
            query = query.Where(p => p.PhanTramGiam > 0);

        if (minPrice.HasValue)
            query = query.Where(p => p.GiaBanCuoi >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(p => p.GiaBanCuoi <= maxPrice.Value);

        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.GiaBanCuoi),
            "price_desc" => query.OrderByDescending(p => p.GiaBanCuoi),
            "discount" => query.OrderByDescending(p => p.PhanTramGiam),
            _ => query.OrderByDescending(p => p.NgayTao)
        };

        var total = await query.CountAsync();
        var entities = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = entities.Select(p => MapSummary(p, _env.WebRootPath)).ToList();
        return new PagedResult<ProductSummaryDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    internal static ProductSummaryDto MapSummary(SanPham p, string? webRootPath)
    {
        var visible = p.DanhGias.Where(r => r.HienThi).ToList();
        return new ProductSummaryDto
        {
            MaSanPham = p.MaSanPham,
            MaSKU = p.MaSKU,
            TenSanPham = p.TenSanPham,
            DuongDan = p.DuongDan,
            MaDanhMuc = p.MaDanhMuc,
            TenDanhMuc = p.DanhMuc?.TenDanhMuc ?? string.Empty,
            ChatLieu = p.ChatLieu,
            MauSac = p.MauSac,
            GiaBan = p.GiaBan,
            PhanTramGiam = p.PhanTramGiam,
            GiaBanCuoi = p.GiaBanCuoi,
            AnhChinh = ProductImageHelper.GetMainImage(p, webRootPath),
            Model3DUrl = ProductImageHelper.GetModel3DUrl(p, webRootPath),
            SaoTrungBinh = visible.Count > 0 ? Math.Round(visible.Average(r => (double)r.SoSao), 1) : 0.0,
            SoDanhGia = visible.Count,
            TongKhaDung = p.TonKhos.Sum(t => t.SoLuongKhaDung)
        };
    }
}
