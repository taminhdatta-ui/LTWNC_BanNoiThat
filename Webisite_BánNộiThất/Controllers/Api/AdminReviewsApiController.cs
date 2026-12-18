using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Models.Api.Admin;

namespace Website_BánNộiThất.Controllers.Api.Admin;

/// <summary>
/// RESTful API quản lý đánh giá sản phẩm dành cho Quản trị viên.
/// </summary>
[ApiController]
[Route("api/admin/reviews")]
[Authorize(Roles = "QuanTri")]
[Produces("application/json")]
public class AdminReviewsApiController : ControllerBase
{
    private readonly QuanLyNoiThatContext _context;

    public AdminReviewsApiController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? productId = null, [FromQuery] bool? visible = null)
    {
        var query = _context.DanhGia
            .AsNoTracking()
            .Include(x => x.MaSanPhamNavigation)
            .Include(x => x.MaKhachHangNavigation).ThenInclude(k => k.MaNguoiDungNavigation)
            .AsQueryable();

        if (productId.HasValue) query = query.Where(x => x.MaSanPham == productId.Value);
        if (visible.HasValue) query = query.Where(x => x.HienThi == visible.Value);

        var items = await query.OrderByDescending(x => x.NgayTao)
            .Select(x => new AdminReviewDto
            {
                MaDanhGia = x.MaDanhGia,
                MaSanPham = x.MaSanPham,
                TenSanPham = x.MaSanPhamNavigation.TenSanPham,
                MaKhachHang = x.MaKhachHang,
                TenKhachHang = x.MaKhachHangNavigation.MaNguoiDungNavigation.HoTen,
                SoSao = x.SoSao,
                BinhLuan = x.BinhLuan,
                HienThi = x.HienThi,
                NgayTao = x.NgayTao
            })
            .ToListAsync();

        return Ok(ApiResponse<List<AdminReviewDto>>.Ok(items, "Lấy danh sách đánh giá thành công."));
    }

    [HttpPatch("{id:int}/visibility")]
    public async Task<IActionResult> SetVisibility(int id, [FromBody] UpdateReviewVisibilityRequest request)
    {
        var review = await _context.DanhGia.FindAsync(id);
        if (review == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy đánh giá."));

        review.HienThi = request.HienThi;
        await _context.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { id, hienThi = review.HienThi },
            review.HienThi ? "Đã hiển thị đánh giá." : "Đã ẩn đánh giá."));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var review = await _context.DanhGia.FindAsync(id);
        if (review == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy đánh giá."));

        _context.DanhGia.Remove(review);
        await _context.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { id }, "Đã xóa đánh giá."));
    }
}
