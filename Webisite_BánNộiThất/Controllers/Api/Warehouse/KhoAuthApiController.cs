using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api.Kho;
using Website_BánNộiThất.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Controllers.Api.Kho;

[ApiController]
[Route("api/warehouse/auth")]
public class KhoAuthApiController : ControllerBase
{
    private readonly FurniturioDbContext _db;
    private readonly AuthService _auth;
    private readonly JwtTokenService _jwt;

    public KhoAuthApiController(FurniturioDbContext db, AuthService auth, JwtTokenService jwt)
    {
        _db = db;
        _auth = auth;
        _jwt = jwt;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Dữ liệu đăng nhập không hợp lệ." });

        var (ok, error, user) = await _auth.ValidateLoginAsync(request.Email, request.Password);
        if (!ok || user == null)
            return Unauthorized(new ApiResultDto { Ok = false, Message = error ?? "Đăng nhập thất bại." });

        if (!string.Equals(user.VaiTro?.TenVaiTro, "NhanVienKho", StringComparison.OrdinalIgnoreCase))
            return StatusCode(StatusCodes.Status403Forbidden, new ApiResultDto { Ok = false, Message = "Cổng này chỉ dành cho tài khoản Nhân viên kho." });

        await _db.Entry(user).Reference(u => u.NhanVienKho).LoadAsync();
        if (user.NhanVienKho != null)
            await _db.Entry(user.NhanVienKho).Reference(nv => nv.Kho).LoadAsync();

        var (token, expiresAt) = _jwt.GenerateToken(user);
        return Ok(new LoginResponseDto
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = AuthService.MapProfile(user)
        });
    }

    [HttpGet("profile")]
    [AllowAnonymous]
    public async Task<ActionResult<StaffProfileDto>> GetProfile()
    {
        var userId = AuthService.GetCurrentUserId(User)
            ?? await _db.NhanVienKhos.Select(n => (int?)n.MaNguoiDung).FirstOrDefaultAsync();

        if (userId == null)
            return NotFound(new ApiResultDto { Ok = false, Message = "Chưa có tài khoản nhân viên kho trong CSDL." });

        var user = await _db.NguoiDungs
            .Include(u => u.VaiTro)
            .Include(u => u.NhanVienKho!).ThenInclude(nv => nv.Kho)
            .FirstOrDefaultAsync(u => u.MaNguoiDung == userId.Value);

        if (user == null) return NotFound(new ApiResultDto { Ok = false, Message = "Không tìm thấy tài khoản." });
        return Ok(AuthService.MapProfile(user));
    }

    [HttpGet("staffs")]
    [AllowAnonymous]
    public async Task<ActionResult<List<StaffProfileDto>>> GetStaffs()
    {
        var staffs = await _db.NguoiDungs
            .Include(u => u.VaiTro)
            .Include(u => u.NhanVienKho!).ThenInclude(nv => nv.Kho)
            .Where(u => u.VaiTro != null && u.VaiTro.TenVaiTro == "NhanVienKho")
            .OrderBy(u => u.MaNguoiDung)
            .ToListAsync();

        return Ok(staffs.Select(AuthService.MapProfile).ToList());
    }

    [HttpPut("profile")]
    [Authorize(Roles = "NhanVienKho")]
    public async Task<ActionResult<UpdateProfileResponseDto>> UpdateProfile([FromBody] UpdateProfileRequestDto request)
    {
        var userId = AuthService.GetCurrentUserId(User);
        if (userId == null) return Unauthorized();

        if (!ModelState.IsValid)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Thông tin hồ sơ không hợp lệ." });

        var user = await _db.NguoiDungs
            .Include(u => u.VaiTro)
            .Include(u => u.NhanVienKho!).ThenInclude(nv => nv.Kho)
            .FirstOrDefaultAsync(u => u.MaNguoiDung == userId.Value);

        if (user == null) return NotFound(new ApiResultDto { Ok = false, Message = "Không tìm thấy tài khoản." });

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var phone = request.SoDienThoai.Trim();

        if (await _db.NguoiDungs.AnyAsync(u => u.Email == normalizedEmail && u.MaNguoiDung != userId.Value))
            return BadRequest(new ApiResultDto { Ok = false, Message = "Email này đã được sử dụng bởi tài khoản khác." });

        if (await _db.NguoiDungs.AnyAsync(u => u.SoDienThoai == phone && u.MaNguoiDung != userId.Value))
            return BadRequest(new ApiResultDto { Ok = false, Message = "Số điện thoại này đã được sử dụng bởi tài khoản khác." });

        user.HoTen = request.HoTen.Trim();
        user.Email = normalizedEmail;
        user.SoDienThoai = phone;
        user.NgayCapNhat = DateTime.Now;
        await _db.SaveChangesAsync();

        var (token, _) = _jwt.GenerateToken(user);
        return Ok(new UpdateProfileResponseDto
        {
            Message = "Cập nhật hồ sơ nhân viên kho thành công.",
            Token = token,
            User = AuthService.MapProfile(user)
        });
    }

    [HttpPost("change-password")]
    [Authorize(Roles = "NhanVienKho")]
    public async Task<ActionResult<ApiResultDto>> ChangePassword([FromBody] ChangePasswordRequestDto request)
    {
        var userId = AuthService.GetCurrentUserId(User);
        if (userId == null) return Unauthorized();

        var user = await _db.NguoiDungs.FindAsync(userId.Value);
        if (user == null) return NotFound(new ApiResultDto { Ok = false, Message = "Không tìm thấy tài khoản." });

        if (!_auth.VerifyPassword(user, request.CurrentPassword))
            return BadRequest(new ApiResultDto { Ok = false, Message = "Mật khẩu hiện tại không đúng." });

        if (string.IsNullOrEmpty(request.NewPassword) || request.NewPassword.Length < 6 || request.NewPassword != request.ConfirmNewPassword)
            return BadRequest(new ApiResultDto { Ok = false, Message = "Mật khẩu mới phải từ 6 ký tự và khớp với mật khẩu xác nhận." });

        user.MatKhauMaHoa = _auth.HashPassword(user, request.NewPassword);
        user.NgayCapNhat = DateTime.Now;
        await _db.SaveChangesAsync();

        return Ok(new ApiResultDto { Ok = true, Message = "Đổi mật khẩu thành công." });
    }
}
