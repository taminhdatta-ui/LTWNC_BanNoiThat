using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers.Api;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;
    private readonly AuthService _auth;
    private readonly JwtTokenService _jwt;

    public AuthApiController(FurniturioDbContext db, AuthService auth, JwtTokenService jwt)
    {
        _db = db;
        _auth = auth;
        _jwt = jwt;
    }

    /// <summary>
    /// Đăng nhập bằng Email và Mật khẩu để nhận JWT Bearer Token.
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<AuthTokenResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] ApiLoginRequest request)
    {
        var (ok, error, user) = await _auth.ValidateLoginAsync(request.Email, request.Password);
        if (!ok || user == null)
            return Unauthorized(ApiResponse<object>.Fail(error ?? "Email hoặc mật khẩu không đúng."));

        var profile = await BuildUserProfileAsync(user);
        var (token, expires) = _jwt.GenerateToken(user);

        return Ok(ApiResponse<AuthTokenResponse>.Ok(new AuthTokenResponse
        {
            AccessToken = token,
            ExpiresAtUtc = expires,
            User = profile
        }, "Đăng nhập thành công."));
    }

    /// <summary>
    /// Đăng ký tài khoản khách hàng mới và nhận JWT Bearer Token.
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<AuthTokenResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] ApiRegisterRequest request)
    {
        var (ok, error, user) = await _auth.RegisterCustomerAsync(
            request.HoTen, request.Email, request.SoDienThoai, request.Password);

        if (!ok || user == null)
        {
            if (error != null && (error.Contains("Email") || error.Contains("Số điện thoại")))
                return Conflict(ApiResponse<object>.Fail(error));
            return BadRequest(ApiResponse<object>.Fail(error ?? "Đăng ký thất bại."));
        }

        var profile = await BuildUserProfileAsync(user);
        var (token, expires) = _jwt.GenerateToken(user);

        return StatusCode(StatusCodes.Status201Created, ApiResponse<AuthTokenResponse>.Ok(new AuthTokenResponse
        {
            AccessToken = token,
            ExpiresAtUtc = expires,
            User = profile
        }, "Đăng ký tài khoản thành công."));
    }

    private async Task<UserProfileDto> BuildUserProfileAsync(NguoiDung user)
    {
        var kh = await _db.KhachHangs.AsNoTracking().FirstOrDefaultAsync(k => k.MaNguoiDung == user.MaNguoiDung);
        return new UserProfileDto
        {
            MaNguoiDung = user.MaNguoiDung,
            Email = user.Email,
            HoTen = user.HoTen,
            SoDienThoai = user.SoDienThoai,
            VaiTro = user.VaiTro?.TenVaiTro ?? "KhachHang",
            GioiTinh = kh?.GioiTinh,
            NgaySinh = kh?.NgaySinh,
            DiemTichLuy = kh?.DiemTichLuy,
            NgayTao = user.NgayTao,
            LanDangNhapCuoi = user.LanDangNhapCuoi
        };
    }
}
