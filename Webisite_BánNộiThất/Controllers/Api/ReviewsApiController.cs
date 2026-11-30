using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers.Api;

[ApiController]
[Route("api/reviews")]
[Produces("application/json")]
public class ReviewsApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;

    public ReviewsApiController(FurniturioDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Cập nhật đánh giá của chính khách hàng sở hữu đánh giá đó.
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "KhachHang")]
    [ProducesResponseType(typeof(ApiResponse<ReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateReview(int id, [FromBody] UpsertReviewRequest request)
    {
        var userId = AuthService.GetCurrentUserId(User);
        if (!userId.HasValue)
            return Unauthorized(ApiResponse<object>.Fail("Phiên đăng nhập không hợp lệ."));

        var rv = await _db.DanhGias
            .Include(r => r.KhachHang!).ThenInclude(k => k.NguoiDung)
            .FirstOrDefaultAsync(r => r.MaDanhGia == id);
        if (rv == null)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy đánh giá với mã {id}."));

        if (rv.MaKhachHang != userId.Value)
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse<object>.Fail("Bạn không có quyền chỉnh sửa đánh giá của người khác."));

        var trimmed = request.BinhLuan.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return BadRequest(ApiResponse<object>.Fail("Vui lòng nhập nội dung nhận xét."));

        rv.SoSao = request.SoSao;
        rv.BinhLuan = trimmed;
        rv.NgayTao = DateTime.Now;
        await _db.SaveChangesAsync();

        var dto = new ReviewDto
        {
            MaDanhGia = rv.MaDanhGia,
            MaSanPham = rv.MaSanPham,
            MaKhachHang = rv.MaKhachHang,
            TenKhachHang = rv.KhachHang?.NguoiDung?.HoTen ?? "Khách hàng",
            SoSao = rv.SoSao,
            BinhLuan = rv.BinhLuan,
            NgayTao = rv.NgayTao
        };
        return Ok(ApiResponse<ReviewDto>.Ok(dto, "Cập nhật đánh giá thành công."));
    }

    /// <summary>
    /// Xóa đánh giá (chỉ chủ sở hữu đánh giá hoặc Quản trị viên).
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "KhachHang,QuanTri")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteReview(int id)
    {
        var userId = AuthService.GetCurrentUserId(User);
        if (!userId.HasValue)
            return Unauthorized(ApiResponse<object>.Fail("Phiên đăng nhập không hợp lệ."));

        var rv = await _db.DanhGias.FirstOrDefaultAsync(r => r.MaDanhGia == id);
        if (rv == null)
            return NotFound(ApiResponse<object>.Fail($"Không tìm thấy đánh giá với mã {id}."));

        if (!User.IsInRole("QuanTri") && rv.MaKhachHang != userId.Value)
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse<object>.Fail("Bạn không có quyền xóa đánh giá của người khác."));

        _db.DanhGias.Remove(rv);
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(null, "Đã xóa đánh giá."));
    }
}
