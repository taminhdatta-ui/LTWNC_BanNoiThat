using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Api.Kho;
using Website_BánNộiThất.Models.Entities;

namespace Website_BánNộiThất.Services;

public class AuthService
{
    public const string AccessTokenClaim = "AccessToken";
    private readonly FurniturioDbContext _db;
    private readonly PasswordHasher<NguoiDung> _hasher = new();

    public AuthService(FurniturioDbContext db)
    {
        _db = db;
    }

    public string HashPassword(NguoiDung user, string plainPassword) =>
        _hasher.HashPassword(user, plainPassword);

    public bool VerifyPassword(NguoiDung user, string plainPassword)
    {
        if (string.IsNullOrEmpty(user.MatKhauMaHoa) || user.MatKhauMaHoa == "HASH_PLACEHOLDER")
            return false;
        var result = _hasher.VerifyHashedPassword(user, user.MatKhauMaHoa, plainPassword);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }

    public async Task<(bool Ok, string? Error, NguoiDung? User)> ValidateLoginAsync(string email, string password)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await _db.NguoiDungs
            .Include(u => u.VaiTro)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

        if (user == null || !VerifyPassword(user, password))
            return (false, "Email hoặc mật khẩu không đúng.", null);

        if (user.TrangThai != 1)
            return (false, "Tài khoản của bạn hiện đang bị khóa.", null);

        user.LanDangNhapCuoi = DateTime.Now;
        await _db.SaveChangesAsync();
        return (true, null, user);
    }

    public async Task<(bool Ok, string? Error, NguoiDung? User)> RegisterCustomerAsync(
        string hoTen, string email, string soDienThoai, string password)
    {
        email = email.Trim().ToLowerInvariant();
        soDienThoai = soDienThoai.Trim();

        if (await _db.NguoiDungs.AnyAsync(u => u.Email == email))
            return (false, "Email đã được đăng ký.", null);

        if (await _db.NguoiDungs.AnyAsync(u => u.SoDienThoai == soDienThoai))
            return (false, "Số điện thoại đã được sử dụng.", null);

        var role = await _db.VaiTros.FirstOrDefaultAsync(r => r.TenVaiTro == "KhachHang");
        if (role == null)
            return (false, "Không tìm thấy vai trò Khách hàng trong hệ thống.", null);

        var user = new NguoiDung
        {
            MaVaiTro = role.MaVaiTro,
            Email = email,
            HoTen = hoTen.Trim(),
            SoDienThoai = soDienThoai,
            TrangThai = 1,
            NgayTao = DateTime.Now
        };
        user.MatKhauMaHoa = HashPassword(user, password);

        _db.NguoiDungs.Add(user);
        await _db.SaveChangesAsync();

        var kh = new KhachHang { MaNguoiDung = user.MaNguoiDung, DiemTichLuy = 100 };
        _db.KhachHangs.Add(kh);
        await _db.SaveChangesAsync();

        _db.GioHangs.Add(new GioHang { MaKhachHang = kh.MaNguoiDung, NgayTao = DateTime.Now });
        await _db.SaveChangesAsync();

        user.VaiTro = role;
        return (true, null, user);
    }

    public static async Task SignInUserAsync(HttpContext httpContext, NguoiDung user, bool rememberMe, string? accessToken = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.MaNguoiDung.ToString()),
            new(ClaimTypes.Name, user.HoTen),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.VaiTro?.TenVaiTro ?? "KhachHang")
        };

        if (!string.IsNullOrEmpty(accessToken))
            claims.Add(new(AccessTokenClaim, accessToken));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        var props = new AuthenticationProperties
        {
            IsPersistent = rememberMe,
            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(rememberMe ? 14 : 1)
        };
        await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);
    }

    public static async Task SignInUserAsync(HttpContext httpContext, StaffProfileDto user, string accessToken, bool rememberMe)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.MaNguoiDung.ToString()),
            new(ClaimTypes.Name, user.HoTen),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.TenVaiTro),
            new(AccessTokenClaim, accessToken)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        var props = new AuthenticationProperties
        {
            IsPersistent = rememberMe,
            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(rememberMe ? 14 : 1)
        };
        await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);
    }

    public static StaffProfileDto MapProfile(NguoiDung user) => new()
    {
        MaNguoiDung = user.MaNguoiDung,
        HoTen = user.HoTen,
        Email = user.Email,
        SoDienThoai = user.SoDienThoai,
        MaNhanVien = user.NhanVienKho?.MaNhanVien ?? "—",
        ChucVu = user.NhanVienKho?.ChucVu ?? user.VaiTro?.MoTa ?? "Nhân viên kho",
        MaKho = user.NhanVienKho?.MaKho ?? 0,
        TenKho = user.NhanVienKho?.Kho?.TenKho ?? "Kho Đà Nẵng",
        DiaChiKho = user.NhanVienKho?.Kho?.DiaChi ?? "",
        NgayVaoLam = user.NhanVienKho?.NgayVaoLam,
        TenVaiTro = user.VaiTro?.TenVaiTro ?? "NhanVienKho"
    };

    public static int? GetCurrentUserId(ClaimsPrincipal user)
    {
        var idStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out var id) ? id : null;
    }

    public static string? GetAccessToken(ClaimsPrincipal user) =>
        user.FindFirstValue(AccessTokenClaim);
}
