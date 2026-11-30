using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers.Api;

[ApiController]
[Route("api/cart")]
[Authorize(Roles = "KhachHang")]
[Produces("application/json")]
public class CartApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;
    private readonly IWebHostEnvironment _env;

    public CartApiController(FurniturioDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    /// <summary>
    /// Lấy giỏ hàng hiện tại của khách hàng đang đăng nhập.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetCart()
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var cartDto = await LoadCartDtoAsync(userId);
        return Ok(ApiResponse<CartDto>.Ok(cartDto, "Lấy giỏ hàng thành công."));
    }

    /// <summary>
    /// Thêm sản phẩm vào giỏ hàng (tự động cộng dồn nếu sản phẩm đã có trong giỏ).
    /// </summary>
    [HttpPost("items")]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddItem([FromBody] AddCartItemRequest request)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;

        var sp = await _db.SanPhams
            .Include(p => p.TonKhos)
            .FirstOrDefaultAsync(p => p.MaSanPham == request.MaSanPham && p.TrangThai == 1);

        if (sp == null)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy sản phẩm với mã {request.MaSanPham}."));

        int stock = sp.TonKhos.Sum(t => t.SoLuongKhaDung);
        if (stock < 1)
            return Conflict(ApiResponse<object>.Fail("Sản phẩm hiện tạm hết hàng."));

        var cart = await EnsureDbCartAsync(userId);
        var line = await _db.ChiTietGioHangs
            .FirstOrDefaultAsync(c => c.MaGioHang == cart.MaGioHang && c.MaSanPham == request.MaSanPham);

        int desiredQty = (line?.SoLuong ?? 0) + request.SoLuong;
        if (desiredQty > stock)
            return Conflict(ApiResponse<object>.Fail($"Số lượng vượt quá tồn kho khả dụng (còn {stock} sản phẩm)."));

        if (line == null)
        {
            _db.ChiTietGioHangs.Add(new ChiTietGioHang
            {
                MaGioHang = cart.MaGioHang,
                MaSanPham = request.MaSanPham,
                SoLuong = Math.Min(desiredQty, 999),
                NgayThem = DateTime.Now
            });
        }
        else
        {
            line.SoLuong = Math.Min(desiredQty, 999);
        }

        cart.NgayCapNhat = DateTime.Now;
        await _db.SaveChangesAsync();

        var cartDto = await LoadCartDtoAsync(userId);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<CartDto>.Ok(cartDto, $"Đã thêm \"{sp.TenSanPham}\" vào giỏ hàng."));
    }

    /// <summary>
    /// Cập nhật số lượng sản phẩm trong giỏ hàng (id là mã sản phẩm MaSanPham; truyền SoLuong = 0 để xóa).
    /// </summary>
    [HttpPut("items/{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateItem(int id, [FromBody] UpdateCartItemRequest request)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var cart = await _db.GioHangs.FirstOrDefaultAsync(g => g.MaKhachHang == userId);
        if (cart == null)
            return NotFound(ApiResponse<object>.Fail("Sản phẩm không có trong giỏ hàng."));

        var line = await _db.ChiTietGioHangs
            .Include(c => c.SanPham!).ThenInclude(p => p.TonKhos)
            .FirstOrDefaultAsync(c => c.MaGioHang == cart.MaGioHang && c.MaSanPham == id);
        if (line == null)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy sản phẩm mã {id} trong giỏ hàng."));

        if (request.SoLuong <= 0)
        {
            _db.ChiTietGioHangs.Remove(line);
        }
        else
        {
            int stock = line.SanPham?.TonKhos.Sum(t => t.SoLuongKhaDung) ?? 0;
            if (request.SoLuong > stock)
                return Conflict(ApiResponse<object>.Fail($"Số lượng vượt quá tồn kho khả dụng (còn {stock} sản phẩm)."));
            line.SoLuong = Math.Min(request.SoLuong, 999);
        }

        cart.NgayCapNhat = DateTime.Now;
        await _db.SaveChangesAsync();

        var cartDto = await LoadCartDtoAsync(userId);
        return Ok(ApiResponse<CartDto>.Ok(cartDto, "Cập nhật giỏ hàng thành công."));
    }

    /// <summary>
    /// Xóa sản phẩm khỏi giỏ hàng (id là mã sản phẩm MaSanPham).
    /// </summary>
    [HttpDelete("items/{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<CartDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveItem(int id)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var cart = await _db.GioHangs.FirstOrDefaultAsync(g => g.MaKhachHang == userId);
        if (cart == null)
            return NotFound(ApiResponse<object>.Fail("Sản phẩm không có trong giỏ hàng."));

        var line = await _db.ChiTietGioHangs
            .FirstOrDefaultAsync(c => c.MaGioHang == cart.MaGioHang && c.MaSanPham == id);
        if (line == null)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy sản phẩm mã {id} trong giỏ hàng."));

        _db.ChiTietGioHangs.Remove(line);
        cart.NgayCapNhat = DateTime.Now;
        await _db.SaveChangesAsync();

        var cartDto = await LoadCartDtoAsync(userId);
        return Ok(ApiResponse<CartDto>.Ok(cartDto, "Đã xóa sản phẩm khỏi giỏ hàng."));
    }

    private async Task<GioHang> EnsureDbCartAsync(int maKhachHang)
    {
        var cart = await _db.GioHangs.FirstOrDefaultAsync(g => g.MaKhachHang == maKhachHang);
        if (cart == null)
        {
            cart = new GioHang { MaKhachHang = maKhachHang, NgayTao = DateTime.Now };
            _db.GioHangs.Add(cart);
            await _db.SaveChangesAsync();
        }
        return cart;
    }

    private async Task<CartDto> LoadCartDtoAsync(int maKhachHang)
    {
        var lines = await _db.ChiTietGioHangs
            .AsNoTracking()
            .Include(c => c.GioHang)
            .Include(c => c.SanPham!).ThenInclude(p => p.HinhAnhs)
            .Include(c => c.SanPham!).ThenInclude(p => p.TonKhos)
            .Where(c => c.GioHang != null && c.GioHang.MaKhachHang == maKhachHang)
            .ToListAsync();

        return new CartDto
        {
            Items = lines.Select(c => new CartItemDto
            {
                MaSanPham = c.MaSanPham,
                MaSKU = c.SanPham?.MaSKU ?? string.Empty,
                TenSanPham = c.SanPham?.TenSanPham ?? string.Empty,
                AnhChinh = ProductImageHelper.GetMainImage(c.SanPham, _env.WebRootPath),
                MauSac = c.SanPham?.MauSac,
                DonGia = c.SanPham?.GiaBanCuoi ?? 0,
                SoLuong = c.SoLuong,
                TonKhaDung = c.SanPham?.TonKhos.Sum(t => t.SoLuongKhaDung) ?? 0
            }).ToList()
        };
    }
}
