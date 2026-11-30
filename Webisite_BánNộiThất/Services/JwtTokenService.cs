using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Website_BánNộiThất.Models.Entities;

namespace Website_BánNộiThất.Services;

/// <summary>
/// Tạo và ký JWT Bearer Token cho RESTful API từ cấu hình an toàn (User Secrets / Environment).
/// </summary>
public class JwtTokenService
{
    private readonly IConfiguration _config;

    public JwtTokenService(IConfiguration config)
    {
        _config = config;
    }

    public (string Token, DateTime ExpiresAtUtc) GenerateToken(NguoiDung user)
    {
        var keyStr = _config["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(keyStr) || Encoding.UTF8.GetByteCount(keyStr) < 32)
            throw new InvalidOperationException("Chưa cấu hình Jwt:Key đủ độ dài tối thiểu 32 bytes trong User Secrets hoặc biến môi trường.");

        var issuer = _config["Jwt:Issuer"] ?? "FurniturioApi";
        var audience = _config["Jwt:Audience"] ?? "FurniturioClients";
        var expiresMinutes = _config.GetValue<int?>("Jwt:ExpiresMinutes") ?? 120;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.MaNguoiDung.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.NameIdentifier, user.MaNguoiDung.ToString()),
            new(ClaimTypes.Name, user.HoTen),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.VaiTro?.TenVaiTro ?? "KhachHang")
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyStr));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddMinutes(expiresMinutes);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expires,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
