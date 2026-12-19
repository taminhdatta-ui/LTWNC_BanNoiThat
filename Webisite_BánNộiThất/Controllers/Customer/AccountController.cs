using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Models.ViewModels;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers;

public class AccountController : Controller
{
    private readonly FurniturioDbContext _db;
    private readonly AuthService _auth;
    private readonly OrderWorkflowService _workflow;
    private readonly JwtTokenService _jwt;

    public AccountController(FurniturioDbContext db, AuthService auth, OrderWorkflowService workflow, JwtTokenService jwt)
    {
        _db = db;
        _auth = auth;
        _workflow = workflow;
        _jwt = jwt;
    }

    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole("NhanVienKho") && string.IsNullOrEmpty(AuthService.GetAccessToken(User)))
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return View(new LoginVm { ReturnUrl = returnUrl });
            }
            return RedirectByRole(User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value);
        }

        return View(new LoginVm { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVm model)
    {
        if (!ModelState.IsValid) return View(model);

        var (ok, error, user) = await _auth.ValidateLoginAsync(model.Email, model.Password);
        if (!ok || user == null)
        {
            ModelState.AddModelError(string.Empty, error ?? "Đăng nhập thất bại.");
            return View(model);
        }

        string? accessToken = null;
        if (string.Equals(user.VaiTro?.TenVaiTro, "NhanVienKho", StringComparison.OrdinalIgnoreCase))
        {
            accessToken = _jwt.GenerateToken(user).Token;
        }

        await AuthService.SignInUserAsync(HttpContext, user, model.RememberMe, accessToken);

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return RedirectByRole(user.VaiTro?.TenVaiTro);
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new RegisterVm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterVm model)
    {
        if (!model.AgreeTerms)
            ModelState.AddModelError(nameof(model.AgreeTerms), "Vui lòng đồng ý với điều khoản sử dụng.");

        if (!ModelState.IsValid) return View(model);

        var (ok, error, user) = await _auth.RegisterCustomerAsync(model.HoTen, model.Email, model.SoDienThoai, model.Password);
        if (!ok || user == null)
        {
            ModelState.AddModelError(string.Empty, error ?? "Đăng ký thất bại.");
            return View(model);
        }

        await AuthService.SignInUserAsync(HttpContext, user, false);
        TempData["Success"] = "Đăng ký tài khoản thành công! Chào mừng bạn đến với Furniturio.";
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();

    [Authorize(Roles = "KhachHang")]
    public async Task<IActionResult> Orders(string status = "all", string? search = null)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var user = await _db.NguoiDungs.FindAsync(userId);
        var allOrders = await _db.DonHangs
            .Include(o => o.ChiTiets).ThenInclude(c => c.SanPham!).ThenInclude(p => p.HinhAnhs)
            .Where(o => o.MaKhachHang == userId)
            .OrderByDescending(o => o.NgayTao)
            .ToListAsync();

        var counts = new Dictionary<string, int>
        {
            ["all"] = allOrders.Count,
            ["pending"] = allOrders.Count(o => o.TrangThaiDon == 0),
            ["processing"] = allOrders.Count(o => o.TrangThaiDon is 1 or 2 or 3),
            ["shipping"] = allOrders.Count(o => o.TrangThaiDon == 4),
            ["completed"] = allOrders.Count(o => o.TrangThaiDon == 5),
            ["cancelled"] = allOrders.Count(o => o.TrangThaiDon is 6 or 7)
        };

        IEnumerable<DonHang> filtered = status switch
        {
            "pending" => allOrders.Where(o => o.TrangThaiDon == 0),
            "processing" => allOrders.Where(o => o.TrangThaiDon is 1 or 2 or 3),
            "shipping" => allOrders.Where(o => o.TrangThaiDon == 4),
            "completed" => allOrders.Where(o => o.TrangThaiDon == 5),
            "cancelled" => allOrders.Where(o => o.TrangThaiDon is 6 or 7),
            _ => allOrders
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(o =>
                o.SoDonHang.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                o.ChiTiets.Any(c => c.TenSanPham.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        return View(new CustomerOrdersVm
        {
            User = user!,
            Orders = filtered.ToList(),
            StatusFilter = status,
            Search = search,
            Counts = counts
        });
    }

    [Authorize(Roles = "KhachHang")]
    public async Task<IActionResult> OrderDetail(int id)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var order = await _db.DonHangs
            .Include(o => o.ChiTiets).ThenInclude(c => c.SanPham!).ThenInclude(p => p.HinhAnhs)
            .Include(o => o.LichSuTrangThais.OrderBy(l => l.NgayThayDoi))
            .Include(o => o.GiaoHang)
            .FirstOrDefaultAsync(o => o.MaDonHang == id && o.MaKhachHang == userId);

        if (order == null) return NotFound();
        ViewBag.CurrentUser = await _db.NguoiDungs.FindAsync(userId);
        return View(order);
    }

    [HttpPost]
    [Authorize(Roles = "KhachHang")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(int maDonHang, string lyDoHuy)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var order = await _db.DonHangs.FirstOrDefaultAsync(o => o.MaDonHang == maDonHang && o.MaKhachHang == userId);
        if (order == null) return NotFound();

        if (string.IsNullOrWhiteSpace(lyDoHuy))
            lyDoHuy = "Khách hàng thay đổi nhu cầu";

        try
        {
            await _workflow.UpdateOrderStatusViaProcedureAsync(maDonHang, 6, userId, lyDoHuy);
            TempData["Success"] = $"Đã hủy đơn hàng #{order.SoDonHang}.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost]
    [Authorize(Roles = "KhachHang")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BuyAgain(int maDonHang)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var order = await _db.DonHangs
            .Include(o => o.ChiTiets)
            .FirstOrDefaultAsync(o => o.MaDonHang == maDonHang && o.MaKhachHang == userId);
        if (order == null) return NotFound();

        var cart = await _db.GioHangs.FirstOrDefaultAsync(g => g.MaKhachHang == userId);
        if (cart == null)
        {
            cart = new GioHang { MaKhachHang = userId };
            _db.GioHangs.Add(cart);
            await _db.SaveChangesAsync();
        }

        foreach (var ct in order.ChiTiets)
        {
            var line = await _db.ChiTietGioHangs.FirstOrDefaultAsync(c => c.MaGioHang == cart.MaGioHang && c.MaSanPham == ct.MaSanPham);
            if (line == null)
                _db.ChiTietGioHangs.Add(new ChiTietGioHang { MaGioHang = cart.MaGioHang, MaSanPham = ct.MaSanPham, SoLuong = ct.SoLuong });
            else
                line.SoLuong = Math.Min(line.SoLuong + ct.SoLuong, 999);
        }
        await _db.SaveChangesAsync();
        return RedirectToAction("Checkout", "Cart");
    }

    [Authorize(Roles = "KhachHang")]
    public async Task<IActionResult> Profile(string tab = "profile")
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var user = await _db.NguoiDungs.FindAsync(userId);
        var profile = await _db.KhachHangs.FindAsync(userId) ?? new KhachHang { MaNguoiDung = userId };
        var addresses = await _db.DiaChis.Where(d => d.MaKhachHang == userId).OrderByDescending(d => d.LaMacDinh).ToListAsync();
        var reviews = await _db.DanhGias
            .Include(r => r.SanPham!).ThenInclude(p => p.HinhAnhs)
            .Where(r => r.MaKhachHang == userId)
            .OrderByDescending(r => r.NgayTao)
            .ToListAsync();

        var wishJson = HttpContext.Session.GetString("FURNITURIO_WISHLIST");
        var wishIds = string.IsNullOrEmpty(wishJson) ? new List<int>() : (JsonSerializer.Deserialize<List<int>>(wishJson) ?? new List<int>());
        var wishProducts = wishIds.Count > 0
            ? (await _db.SanPhams.Include(p => p.DanhMuc).Include(p => p.HinhAnhs).Include(p => p.DanhGias).Include(p => p.TonKhos)
                .Where(p => wishIds.Contains(p.MaSanPham)).ToListAsync())
                .Select(ProductsController.MapCard).ToList()
            : new List<ProductCardVm>();

        return View(new CustomerProfileVm
        {
            User = user!,
            Profile = profile,
            Addresses = addresses,
            WishlistProducts = wishProducts,
            MyReviews = reviews,
            ActiveTab = tab
        });
    }

    [HttpPost]
    [Authorize(Roles = "KhachHang")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(string hoTen, string soDienThoai, string? gioiTinh, DateOnly? ngaySinh)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var user = await _db.NguoiDungs.Include(u => u.VaiTro).FirstOrDefaultAsync(u => u.MaNguoiDung == userId);
        var kh = await _db.KhachHangs.FindAsync(userId);
        if (user == null || kh == null) return NotFound();

        var trimmedName = hoTen?.Trim() ?? string.Empty;
        var trimmedPhone = soDienThoai?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmedName) || !System.Text.RegularExpressions.Regex.IsMatch(trimmedPhone, @"^[0-9+]{9,15}$"))
        {
            TempData["Error"] = "Họ tên không được trống và số điện thoại phải từ 9–15 chữ số.";
            return RedirectToAction(nameof(Profile));
        }

        if (await _db.NguoiDungs.AnyAsync(u => u.SoDienThoai == trimmedPhone && u.MaNguoiDung != userId))
        {
            TempData["Error"] = "Số điện thoại đã được tài khoản khác sử dụng.";
            return RedirectToAction(nameof(Profile));
        }

        user.HoTen = trimmedName;
        user.SoDienThoai = trimmedPhone;
        user.NgayCapNhat = DateTime.Now;
        kh.GioiTinh = string.IsNullOrEmpty(gioiTinh) ? null : gioiTinh;
        kh.NgaySinh = ngaySinh;
        await _db.SaveChangesAsync();

        // Cấp lại cookie để Navbar hiển thị họ tên mới, giữ nguyên lựa chọn "Ghi nhớ đăng nhập" hiện tại
        var currentAuth = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await AuthService.SignInUserAsync(HttpContext, user, currentAuth.Properties?.IsPersistent ?? false);
        TempData["Success"] = "Đã cập nhật thông tin cá nhân.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [Authorize(Roles = "KhachHang")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmNewPassword)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var user = await _db.NguoiDungs.FindAsync(userId);
        if (user == null) return NotFound();

        if (!_auth.VerifyPassword(user, currentPassword))
        {
            TempData["Error"] = "Mật khẩu hiện tại không đúng.";
            return RedirectToAction(nameof(Profile));
        }
        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6 || newPassword != confirmNewPassword)
        {
            TempData["Error"] = "Mật khẩu mới phải từ 6 ký tự và khớp với xác nhận.";
            return RedirectToAction(nameof(Profile));
        }

        user.MatKhauMaHoa = _auth.HashPassword(user, newPassword);
        user.NgayCapNhat = DateTime.Now;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đổi mật khẩu thành công!";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [Authorize(Roles = "KhachHang")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAddress(string tenNguoiNhan, string sdtNguoiNhan, string tinhThanh, string quanHuyen, string phuongXa, string diaChiCuThe, bool laMacDinh)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        if (laMacDinh)
        {
            var oldDefaults = await _db.DiaChis.Where(d => d.MaKhachHang == userId && d.LaMacDinh).ToListAsync();
            foreach (var d in oldDefaults) d.LaMacDinh = false;
            await _db.SaveChangesAsync();
        }
        else if (!await _db.DiaChis.AnyAsync(d => d.MaKhachHang == userId))
        {
            laMacDinh = true;
        }

        _db.DiaChis.Add(new DiaChi
        {
            MaKhachHang = userId,
            TenNguoiNhan = tenNguoiNhan.Trim(),
            SdtNguoiNhan = sdtNguoiNhan.Trim(),
            TinhThanh = tinhThanh.Trim(),
            QuanHuyen = quanHuyen.Trim(),
            PhuongXa = phuongXa.Trim(),
            DiaChiCuThe = diaChiCuThe.Trim(),
            LaMacDinh = laMacDinh,
            NgayTao = DateTime.Now
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã thêm địa chỉ giao hàng mới.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [Authorize(Roles = "KhachHang")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefaultAddress(int id)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var addrs = await _db.DiaChis.Where(d => d.MaKhachHang == userId).ToListAsync();
        foreach (var d in addrs) d.LaMacDinh = d.MaDiaChi == id;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã đặt địa chỉ mặc định.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [Authorize(Roles = "KhachHang")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        var addr = await _db.DiaChis.FirstOrDefaultAsync(d => d.MaDiaChi == id && d.MaKhachHang == userId);
        if (addr != null)
        {
            _db.DiaChis.Remove(addr);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã xóa địa chỉ.";
        }
        return RedirectToAction(nameof(Profile));
    }

    private IActionResult RedirectByRole(string? role) => role switch
    {
        "QuanTri" => RedirectToAction("Index", "Dashboard", new { area = "Admin" }),
        "NhanVienKho" => RedirectToAction("Index", "Warehouse"),
        "NhanVienGiaoHang" => RedirectToAction("Dashboard", "DeliveryPortal"),
        _ => RedirectToAction("Index", "Home")
    };
}
