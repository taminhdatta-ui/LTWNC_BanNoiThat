using System.Security.Claims;
using Furniturio_Kho_MVC.Models.ApiContracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Furniturio_Kho_MVC.Services;

public static class AuthService
{
    public const string AccessTokenClaim = "AccessToken";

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

    public static int? GetCurrentUserId(ClaimsPrincipal user)
    {
        var idStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out var id) ? id : null;
    }

    public static string? GetAccessToken(ClaimsPrincipal user) =>
        user.FindFirstValue(AccessTokenClaim);
}
