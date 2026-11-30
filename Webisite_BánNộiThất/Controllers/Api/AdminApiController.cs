using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers.Api;

[ApiController]
[Produces("application/json")]
public class AdminApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;
    private readonly OrderWorkflowService _workflow;

    public AdminApiController(FurniturioDbContext db, OrderWorkflowService workflow)
    {
        _db = db;
        _workflow = workflow;
    }

    /// <summary>
    /// Kiểm tra và tính số tiền giảm của mã khuyến mãi theo tạm tính đơn hàng.
    /// </summary>
    [HttpGet("api/promotions/validate")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ValidatePromotion([FromQuery] string? code, [FromQuery] decimal subtotal)
    {
        if (string.IsNullOrWhiteSpace(code))
            return BadRequest(ApiResponse<object>.Fail("Vui lòng nhập mã giảm giá."));

        if (subtotal < 0)
            return BadRequest(ApiResponse<object>.Fail("Giá trị tạm tính không hợp lệ."));

        var now = DateTime.Now;
        var km = await _db.KhuyenMais.AsNoTracking().FirstOrDefaultAsync(k =>
            k.MaCode == code.Trim().ToUpper() && k.HoatDong && k.NgayBatDau <= now && k.NgayKetThuc >= now);

        if (km == null)
            return NotFound(ApiResponse<object>.Fail("Mã giảm giá không tồn tại hoặc đã hết hạn."));

        if (km.GioiHanSuDung.HasValue && km.DaSuDung >= km.GioiHanSuDung.Value)
            return Conflict(ApiResponse<object>.Fail("Mã giảm giá đã hết lượt sử dụng."));

        if (subtotal < km.DonToiThieu)
            return BadRequest(ApiResponse<object>.Fail($"Đơn tối thiểu {km.DonToiThieu:N0}đ để áp dụng mã này."));

        decimal discount = km.LoaiGiam == "PERCENT"
            ? Math.Round(subtotal * km.GiaTriGiam / 100m, 0)
            : km.GiaTriGiam;

        if (km.GiamToiDa.HasValue && discount > km.GiamToiDa.Value)
            discount = km.GiamToiDa.Value;
        if (discount > subtotal) discount = subtotal;

        return Ok(ApiResponse<object>.Ok(new { code = km.MaCode, discount }, $"Áp dụng mã {km.MaCode} thành công."));
    }

    /// <summary>
    /// Thống kê tổng quan dành cho Quản trị viên.
    /// </summary>
    [HttpGet("api/admin/dashboard")]
    [Authorize(Roles = "QuanTri")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetDashboard()
    {
        var totalOrders = await _db.DonHangs.CountAsync();
        var totalRevenue = await _db.DonHangs.Where(o => o.TrangThaiDon == 5).SumAsync(o => (decimal?)o.TongTien) ?? 0m;
        var pendingOrders = await _db.DonHangs.CountAsync(o => o.TrangThaiDon == 0);
        var totalCustomers = await _db.KhachHangs.CountAsync();
        var totalProducts = await _db.SanPhams.CountAsync(p => p.TrangThai == 1);

        return Ok(ApiResponse<object>.Ok(new
        {
            totalOrders,
            totalRevenue,
            pendingOrders,
            totalCustomers,
            totalProducts
        }, "Lấy thống kê quản trị thành công."));
    }

    /// <summary>
    /// Danh sách tất cả đơn hàng dành cho Quản trị viên.
    /// </summary>
    [HttpGet("api/admin/orders")]
    [Authorize(Roles = "QuanTri")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<OrderSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllOrders([FromQuery] byte? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.DonHangs.AsNoTracking().AsQueryable();
        if (status.HasValue)
            query = query.Where(o => o.TrangThaiDon == status.Value);

        var total = await query.CountAsync();
        var rows = await query.OrderByDescending(o => o.NgayTao).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var result = new PagedResult<OrderSummaryDto>
        {
            Items = rows.Select(OrdersApiController.MapSummary).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
        return Ok(ApiResponse<PagedResult<OrderSummaryDto>>.Ok(result, "Lấy danh sách đơn hàng quản trị thành công."));
    }

    /// <summary>
    /// Quản trị viên cập nhật trạng thái đơn hàng thông qua stored procedure sp_CapNhatTrangThaiDon.
    /// </summary>
    [HttpPatch("api/admin/orders/{id:int}/status")]
    [Authorize(Roles = "QuanTri")]
    [ProducesResponseType(typeof(ApiResponse<OrderDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusRequest request)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var exists = await _db.DonHangs.AnyAsync(o => o.MaDonHang == id);
        if (!exists)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy đơn hàng với mã {id}."));

        try
        {
            await _workflow.UpdateOrderStatusViaProcedureAsync(id, request.TrangThaiMoi, userId, request.GhiChu);
            var updated = await _db.DonHangs.AsNoTracking().Include(o => o.ChiTiets).FirstAsync(o => o.MaDonHang == id);
            return Ok(ApiResponse<OrderDetailDto>.Ok(OrdersApiController.MapDetail(updated), "Cập nhật trạng thái đơn hàng thành công."));
        }
        catch (SqlException ex) when (ex.Number is >= 50000 and <= 50999)
        {
            return BadRequest(ApiResponse<object>.Fail(ex.Message));
        }
    }
}
