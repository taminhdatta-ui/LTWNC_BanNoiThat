using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Furniturio_Kho_API.Data;
using Furniturio_Kho_API.Models.DTOs;
using Furniturio_Kho_API.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Furniturio_Kho_API.Services;

public class AuthService
{
    private readonly FurniturioDbContext _db;
    private readonly IConfiguration _config;
    private readonly PasswordHasher<NguoiDung> _hasher = new();

    public AuthService(FurniturioDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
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
            .Include(u => u.NhanVienKho!).ThenInclude(nv => nv.Kho)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

        if (user == null || !VerifyPassword(user, password))
            return (false, "Email hoặc mật khẩu không đúng.", null);

        if (user.TrangThai != 1)
            return (false, "Tài khoản của bạn hiện đang bị khóa.", null);

        var roleName = user.VaiTro?.TenVaiTro;
        if (roleName != "NhanVienKho")
            return (false, "Cổng này chỉ dành cho tài khoản Nhân viên kho.", null);

        user.LanDangNhapCuoi = DateTime.Now;
        await _db.SaveChangesAsync();
        return (true, null, user);
    }

    public (string Token, DateTime ExpiresAt) GenerateJwtToken(NguoiDung user)
    {
        var jwtSection = _config.GetSection("Jwt");
        var keyStr = jwtSection["Key"] ?? "FurniturioKhoSecretKey_2026_SuperSecureLongKey_32BytesMin!";
        var issuer = jwtSection["Issuer"] ?? "Furniturio_Kho_API";
        var audience = jwtSection["Audience"] ?? "Furniturio_Kho_MVC";
        var expiresHours = int.TryParse(jwtSection["ExpiresHours"], out var h) ? h : 24;

        var expiresAt = DateTime.UtcNow.AddHours(expiresHours);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.MaNguoiDung.ToString()),
            new(ClaimTypes.Name, user.HoTen),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.VaiTro?.TenVaiTro ?? "NhanVienKho"),
            new("MaKho", (user.NhanVienKho?.MaKho ?? 0).ToString()),
            new("TenKho", user.NhanVienKho?.Kho?.TenKho ?? "Kho Đà Nẵng")
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyStr));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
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
}
