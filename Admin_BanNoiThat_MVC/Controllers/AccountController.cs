using System.Security.Claims;
using Admin_BanNoiThat_MVC.Data;
using Admin_BanNoiThat_MVC.Models.Entities;
using Admin_BanNoiThat_MVC.ViewModels.Account;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Admin_BanNoiThat_MVC.Controllers;

public class AccountController : Controller
{
    private const string AdminRoleName = "QuanTri";
    private readonly QuanLyNoiThatContext _context;
    private readonly IPasswordHasher<NguoiDung> _passwordHasher;

    public AccountController(
        QuanLyNoiThatContext context,
        IPasswordHasher<NguoiDung> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole(AdminRoleName))
            {
                if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Index", "Dashboard");
            }

            return RedirectToAction(nameof(AccessDenied));
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var normalizedEmail = model.Email.Trim().ToLowerInvariant();

        var user = await _context.NguoiDungs
            .Include(x => x.MaVaiTroNavigation)
            .FirstOrDefaultAsync(x => x.Email.ToLower() == normalizedEmail);

        if (user == null || !VerifyPassword(user, model.MatKhau, out var needsRehash))
        {
            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng.");
            return View(model);
        }

        if (user.TrangThai != 1)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản đang bị khóa hoặc ngừng hoạt động.");
            return View(model);
        }

        var roleName = user.MaVaiTroNavigation?.TenVaiTro;
        if (!string.Equals(roleName, AdminRoleName, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty, "Tài khoản không có quyền truy cập khu vực quản trị.");
            return View(model);
        }

        if (needsRehash)
            user.MatKhauMaHoa = _passwordHasher.HashPassword(user, model.MatKhau);

        user.LanDangNhapCuoi = DateTime.Now;
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Không chặn đăng nhập nếu chỉ lỗi cập nhật timestamp đăng nhập cuối.
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.MaNguoiDung.ToString()),
            new(ClaimTypes.Name, user.HoTen),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, roleName!)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        var authProperties = new AuthenticationProperties
        {
            IsPersistent = model.GhiNhoDangNhap,
            ExpiresUtc = model.GhiNhoDangNhap
                ? DateTimeOffset.UtcNow.AddDays(7)
                : DateTimeOffset.UtcNow.AddHours(8)
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            authProperties);

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);

        return RedirectToAction("Index", "Dashboard");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private bool VerifyPassword(NguoiDung user, string plainPassword, out bool needsRehash)
    {
        needsRehash = false;
        if (string.IsNullOrWhiteSpace(user.MatKhauMaHoa))
            return false;

        try
        {
            var result = _passwordHasher.VerifyHashedPassword(user, user.MatKhauMaHoa, plainPassword);
            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                needsRehash = true;
                return true;
            }

            return result == PasswordVerificationResult.Success;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
