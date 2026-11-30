using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers.Api;

[ApiController]
[Route("api/users")]
[Authorize]
[Produces("application/json")]
public class UsersApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;

    public UsersApiController(FurniturioDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Lấy thông tin hồ sơ của tài khoản đang đăng nhập (không bao gồm mật khẩu).
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMe()
    {
        var userId = AuthService.GetCurrentUserId(User);
        if (!userId.HasValue)
            return Unauthorized(ApiResponse<object>.Fail("Phiên đăng nhập không hợp lệ."));

        var user = await _db.NguoiDungs
            .AsNoTracking()
            .Include(u => u.VaiTro)
            .Include(u => u.KhachHang)
            .FirstOrDefaultAsync(u => u.MaNguoiDung == userId.Value);

        if (user == null)
            return NotFound(ApiResponse<object>.Fail("Không tìm thấy thông tin người dùng."));

        return Ok(ApiResponse<UserProfileDto>.Ok(MapProfile(user), "Lấy thông tin người dùng thành công."));
    }

    /// <summary>
    /// Cập nhật thông tin cá nhân của tài khoản đang đăng nhập.
    /// </summary>
    [HttpPut("me")]
    [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateProfileRequest request)
    {
        var userId = AuthService.GetCurrentUserId(User);
        if (!userId.HasValue)
            return Unauthorized(ApiResponse<object>.Fail("Phiên đăng nhập không hợp lệ."));

        var user = await _db.NguoiDungs
            .Include(u => u.VaiTro)
            .Include(u => u.KhachHang)
            .FirstOrDefaultAsync(u => u.MaNguoiDung == userId.Value);

        if (user == null)
            return NotFound(ApiResponse<object>.Fail("Không tìm thấy tài khoản."));

        var newPhone = request.SoDienThoai.Trim();
        var phoneInUse = await _db.NguoiDungs.AnyAsync(u => u.SoDienThoai == newPhone && u.MaNguoiDung != userId.Value);
        if (phoneInUse)
            return Conflict(ApiResponse<object>.Fail("Số điện thoại đã được tài khoản khác sử dụng."));

        if (request.NgaySinh.HasValue && request.NgaySinh.Value < new DateOnly(1900, 1, 1))
            return BadRequest(ApiResponse<object>.Fail("Ngày sinh không hợp lệ (phải từ năm 1900 trở đi)."));

        user.HoTen = request.HoTen.Trim();
        user.SoDienThoai = newPhone;
        user.NgayCapNhat = DateTime.Now;

        if (user.KhachHang != null)
        {
            user.KhachHang.GioiTinh = string.IsNullOrWhiteSpace(request.GioiTinh) ? null : request.GioiTinh.Trim();
            user.KhachHang.NgaySinh = request.NgaySinh;
        }

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<UserProfileDto>.Ok(MapProfile(user), "Cập nhật thông tin cá nhân thành công."));
    }

    private static UserProfileDto MapProfile(Models.Entities.NguoiDung user) => new()
    {
        MaNguoiDung = user.MaNguoiDung,
        Email = user.Email,
        HoTen = user.HoTen,
        SoDienThoai = user.SoDienThoai,
        VaiTro = user.VaiTro?.TenVaiTro ?? string.Empty,
        GioiTinh = user.KhachHang?.GioiTinh,
        NgaySinh = user.KhachHang?.NgaySinh,
        DiemTichLuy = user.KhachHang?.DiemTichLuy,
        NgayTao = user.NgayTao,
        LanDangNhapCuoi = user.LanDangNhapCuoi
    };
}
