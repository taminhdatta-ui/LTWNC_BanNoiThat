using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api;

namespace Website_BánNộiThất.Controllers.Api;

[ApiController]
[Produces("application/json")]
public class PromotionsApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;

    public PromotionsApiController(FurniturioDbContext db)
    {
        _db = db;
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
}
