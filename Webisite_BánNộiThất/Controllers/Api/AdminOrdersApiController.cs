using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Controllers.Api;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers.Api.Admin;

/// <summary>
/// RESTful API quản lý đơn hàng dành cho Quản trị viên.
/// </summary>
[ApiController]
[Route("api/admin/orders")]
[Authorize(Roles = "QuanTri")]
[Produces("application/json")]
public class AdminOrdersApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;
    private readonly OrderWorkflowService _workflow;

    public AdminOrdersApiController(FurniturioDbContext db, OrderWorkflowService workflow)
    {
        _db = db;
        _workflow = workflow;
    }

    /// <summary>
    /// Danh sách tất cả đơn hàng dành cho Quản trị viên.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<OrderSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllOrders(
        [FromQuery] byte? status = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.DonHangs.AsNoTracking().AsQueryable();
        if (status.HasValue)
            query = query.Where(o => o.TrangThaiDon == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(o => o.SoDonHang.Contains(term) || o.TenNguoiNhan.Contains(term) || o.SdtNguoiNhan.Contains(term));
        }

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
    /// Chi tiết đơn hàng quản trị.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<OrderDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var order = await _db.DonHangs.AsNoTracking().Include(o => o.ChiTiets).FirstOrDefaultAsync(o => o.MaDonHang == id);
        if (order == null)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy đơn hàng với mã {id}."));

        return Ok(ApiResponse<OrderDetailDto>.Ok(OrdersApiController.MapDetail(order), "Lấy chi tiết đơn hàng thành công."));
    }

    /// <summary>
    /// Quản trị viên cập nhật trạng thái đơn hàng thông qua stored procedure sp_CapNhatTrangThaiDon.
    /// </summary>
    [HttpPatch("{id:int}/status")]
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
