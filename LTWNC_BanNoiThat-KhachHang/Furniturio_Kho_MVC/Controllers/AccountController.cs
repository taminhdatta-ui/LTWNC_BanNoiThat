using System.Security.Claims;
using Furniturio_Kho_MVC.Models.ViewModels;
using Furniturio_Kho_MVC.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace Furniturio_Kho_MVC.Controllers;

public class AccountController : Controller
{
    private readonly KhoApiClient _api;

    public AccountController(KhoApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            var hasToken = !string.IsNullOrEmpty(AuthService.GetAccessToken(User));
            if (role == "NhanVienKho" && hasToken)
                return RedirectToAction("Index", "Warehouse");
            if (role != "NhanVienKho")
                return RedirectToAction(nameof(AccessDenied));
        }

        return View(new LoginVm { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVm model)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            var (ok, error, data) = await _api.LoginAsync(model.Email, model.Password);
            if (!ok || data == null)
            {
                ModelState.AddModelError(string.Empty, error ?? "Đăng nhập thất bại.");
                return View(model);
            }

            await AuthService.SignInUserAsync(HttpContext, data.User, data.Token, model.RememberMe);

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            return RedirectToAction("Index", "Warehouse");
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "Không kết nối được tới Furniturio_Kho_API. Vui lòng khởi chạy project API trước.");
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    public IActionResult AccessDenied() => View();
}
