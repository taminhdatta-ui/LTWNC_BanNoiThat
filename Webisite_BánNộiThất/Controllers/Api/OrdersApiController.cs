using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers.Api;

[ApiController]
[Route("api/orders")]
[Authorize]
[Produces("application/json")]
public class OrdersApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;
    private readonly OrderWorkflowService _workflow;

    public OrdersApiController(FurniturioDbContext db, OrderWorkflowService workflow)
    {
        _db = db;
        _workflow = workflow;
    }

    /// <summary>
    /// Lấy danh sách đơn hàng của khách hàng đang đăng nhập.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "KhachHang")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<OrderSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyOrders(
        [FromQuery] byte? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.DonHangs
            .AsNoTracking()
            .Where(o => o.MaKhachHang == userId);

        if (status.HasValue)
            query = query.Where(o => o.TrangThaiDon == status.Value);

        var total = await query.CountAsync();
        var rows = await query
            .OrderByDescending(o => o.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var result = new PagedResult<OrderSummaryDto>
        {
            Items = rows.Select(MapSummary).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };

        return Ok(ApiResponse<PagedResult<OrderSummaryDto>>.Ok(result, "Lấy danh sách đơn hàng thành công."));
    }

    /// <summary>
    /// Xem chi tiết đơn hàng (chỉ chủ đơn hàng hoặc Quản trị viên).
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = "KhachHang,QuanTri")]
    [ProducesResponseType(typeof(ApiResponse<OrderDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrderDetail(int id)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var order = await _db.DonHangs
            .AsNoTracking()
            .Include(o => o.ChiTiets)
            .FirstOrDefaultAsync(o => o.MaDonHang == id);

        if (order == null)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy đơn hàng với mã {id}."));

        if (!User.IsInRole("QuanTri") && order.MaKhachHang != userId)
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse<object>.Fail("Bạn không có quyền xem đơn hàng của người khác."));

        return Ok(ApiResponse<OrderDetailDto>.Ok(MapDetail(order), "Lấy chi tiết đơn hàng thành công."));
    }

    /// <summary>
    /// Tạo đơn hàng mới từ giỏ hàng hiện tại (tồn kho, giá bán và giảm giá được tính hoàn toàn ở Server).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "KhachHang")]
    [ProducesResponseType(typeof(ApiResponse<OrderDetailDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;

        int maDiaChi;
        if (request.MaDiaChi.HasValue && request.MaDiaChi.Value > 0)
        {
            var addr = await _db.DiaChis.FirstOrDefaultAsync(d =>
                d.MaDiaChi == request.MaDiaChi.Value && d.MaKhachHang == userId);
            if (addr == null)
                return BadRequest(ApiResponse<object>.Fail("Địa chỉ giao hàng đã chọn không tồn tại hoặc không thuộc tài khoản của bạn."));
            maDiaChi = addr.MaDiaChi;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.TenNguoiNhan) ||
                string.IsNullOrWhiteSpace(request.SdtNguoiNhan) ||
                string.IsNullOrWhiteSpace(request.TinhThanh) ||
                string.IsNullOrWhiteSpace(request.QuanHuyen) ||
                string.IsNullOrWhiteSpace(request.PhuongXa) ||
                string.IsNullOrWhiteSpace(request.DiaChiCuThe))
            {
                return BadRequest(ApiResponse<object>.Fail(
                    "Vui lòng cung cấp MaDiaChi hợp lệ hoặc đầy đủ thông tin địa chỉ giao hàng mới (TenNguoiNhan, SdtNguoiNhan, TinhThanh, QuanHuyen, PhuongXa, DiaChiCuThe)."));
            }

            var hasDefault = await _db.DiaChis.AnyAsync(d => d.MaKhachHang == userId && d.LaMacDinh);
            var newAddr = new DiaChi
            {
                MaKhachHang = userId,
                TenNguoiNhan = request.TenNguoiNhan.Trim(),
                SdtNguoiNhan = request.SdtNguoiNhan.Trim(),
                TinhThanh = request.TinhThanh.Trim(),
                QuanHuyen = request.QuanHuyen.Trim(),
                PhuongXa = request.PhuongXa.Trim(),
                DiaChiCuThe = request.DiaChiCuThe.Trim(),
                LaMacDinh = !hasDefault,
                NgayTao = DateTime.Now
            };
            _db.DiaChis.Add(newAddr);
            await _db.SaveChangesAsync();
            maDiaChi = newAddr.MaDiaChi;
        }

        // Phí vận chuyển tính theo quy tắc server dựa trên giỏ hàng (miễn phí từ 5 triệu hoặc 0đ tiêu chuẩn)
        var cart = await _db.GioHangs
            .Include(g => g.ChiTiets).ThenInclude(c => c.SanPham)
            .FirstOrDefaultAsync(g => g.MaKhachHang == userId);

        if (cart == null || cart.ChiTiets.Count == 0)
            return BadRequest(ApiResponse<object>.Fail("Giỏ hàng của bạn đang trống."));

        decimal serverSubtotal = cart.ChiTiets.Sum(c => (c.SanPham?.GiaBanCuoi ?? 0) * c.SoLuong);
        decimal phiVanChuyen = serverSubtotal >= 5000000m ? 0m : 40000m;

        try
        {
            int maDonHang = await _workflow.PlaceOrderViaProcedureAsync(
                userId,
                maDiaChi,
                request.PhuongThucThanhToan,
                request.MaCode,
                request.GhiChu,
                phiVanChuyen);

            var kh = await _db.KhachHangs.FindAsync(userId);
            var don = await _db.DonHangs.Include(o => o.ChiTiets).FirstOrDefaultAsync(o => o.MaDonHang == maDonHang);
            if (kh != null && don != null)
            {
                kh.DiemTichLuy += (int)(don.TongTien / 10000m);
                if (request.PhuongThucThanhToan != "COD")
                {
                    don.TrangThaiThanhToan = 1;
                    var tt = await _db.ThanhToans.FirstOrDefaultAsync(t => t.MaDonHang == maDonHang);
                    if (tt != null)
                    {
                        tt.TrangThai = 1;
                        tt.NgayThanhToan = DateTime.Now;
                        tt.MaGiaoDich = $"TXN{DateTime.Now:yyyyMMddHHmmss}";
                    }
                }
                await _db.SaveChangesAsync();
            }

            return StatusCode(StatusCodes.Status201Created,
                ApiResponse<OrderDetailDto>.Ok(MapDetail(don!), "Đặt hàng thành công."));
        }
        catch (SqlException ex) when (ex.Number is >= 50000 and <= 50999)
        {
            int status = ex.Number == 50003 ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
            return StatusCode(status, ApiResponse<object>.Fail(ex.Message));
        }
    }

    /// <summary>
    /// Hủy đơn hàng của chính khách hàng (khi trạng thái đơn còn cho phép hủy).
    /// </summary>
    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = "KhachHang")]
    [ProducesResponseType(typeof(ApiResponse<OrderDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelOrder(int id, [FromBody] CancelOrderRequest? request)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var order = await _db.DonHangs.FirstOrDefaultAsync(o => o.MaDonHang == id);
        if (order == null)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy đơn hàng với mã {id}."));

        if (order.MaKhachHang != userId)
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse<object>.Fail("Bạn không có quyền hủy đơn hàng của người khác."));

        var reason = string.IsNullOrWhiteSpace(request?.LyDoHuy)
            ? "Khách hàng hủy qua API"
            : request!.LyDoHuy!.Trim();

        try
        {
            await _workflow.UpdateOrderStatusViaProcedureAsync(id, 6, userId, reason);
            var updated = await _db.DonHangs.AsNoTracking().Include(o => o.ChiTiets).FirstAsync(o => o.MaDonHang == id);
            return Ok(ApiResponse<OrderDetailDto>.Ok(MapDetail(updated), $"Đã hủy đơn hàng #{updated.SoDonHang}."));
        }
        catch (SqlException ex) when (ex.Number is >= 50000 and <= 50999)
        {
            return BadRequest(ApiResponse<object>.Fail(ex.Message));
        }
    }

    internal static OrderSummaryDto MapSummary(DonHang o) => new()
    {
        MaDonHang = o.MaDonHang,
        SoDonHang = o.SoDonHang,
        TrangThaiDon = o.TrangThaiDon,
        TenTrangThaiDon = OrderWorkflowService.GetOrderStatusLabel(o.TrangThaiDon),
        TrangThaiThanhToan = o.TrangThaiThanhToan,
        TenTrangThaiThanhToan = OrderWorkflowService.GetPaymentStatusLabel(o.TrangThaiThanhToan),
        PhuongThucThanhToan = o.PhuongThucThanhToan,
        TamTinh = o.TamTinh,
        TienGiam = o.TienGiam,
        PhiVanChuyen = o.PhiVanChuyen,
        TongTien = o.TongTien,
        NgayTao = o.NgayTao
    };

    internal static OrderDetailDto MapDetail(DonHang o) => new()
    {
        MaDonHang = o.MaDonHang,
        SoDonHang = o.SoDonHang,
        MaKhachHang = o.MaKhachHang,
        TrangThaiDon = o.TrangThaiDon,
        TenTrangThaiDon = OrderWorkflowService.GetOrderStatusLabel(o.TrangThaiDon),
        TrangThaiThanhToan = o.TrangThaiThanhToan,
        TenTrangThaiThanhToan = OrderWorkflowService.GetPaymentStatusLabel(o.TrangThaiThanhToan),
        PhuongThucThanhToan = o.PhuongThucThanhToan,
        TenNguoiNhan = o.TenNguoiNhan,
        SdtNguoiNhan = o.SdtNguoiNhan,
        DiaChiGiaoHang = o.DiaChiGiaoHang,
        TamTinh = o.TamTinh,
        TienGiam = o.TienGiam,
        PhiVanChuyen = o.PhiVanChuyen,
        TongTien = o.TongTien,
        GhiChu = o.GhiChu,
        LyDoHuy = o.LyDoHuy,
        NgayTao = o.NgayTao,
        Items = o.ChiTiets.Select(c => new OrderItemDto
        {
            MaSanPham = c.MaSanPham,
            TenSanPham = c.TenSanPham,
            SoLuong = c.SoLuong,
            DonGia = c.DonGia,
            ThanhTien = c.ThanhTien
        }).ToList()
    };
}
