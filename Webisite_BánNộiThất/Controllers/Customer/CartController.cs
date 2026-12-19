using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Models.ViewModels;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers;

public class CartController : Controller
{
    private readonly FurniturioDbContext _db;
    private readonly OrderWorkflowService _workflow;
    private readonly IWebHostEnvironment _env;
    private const string SessionCartKey = "FURNITURIO_CART";

    public CartController(FurniturioDbContext db, OrderWorkflowService workflow, IWebHostEnvironment env)
    {
        _db = db;
        _workflow = workflow;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        var items = await GetCartItemsAsync();
        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Count()
    {
        var items = await GetCartItemsAsync();
        return Json(new { count = items.Sum(i => i.SoLuong) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, bool buyNow = false)
    {
        if (quantity < 1) quantity = 1;
        var sp = await _db.SanPhams
            .Include(p => p.TonKhos)
            .FirstOrDefaultAsync(p => p.MaSanPham == productId && p.TrangThai == 1);

        if (sp == null)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { ok = false, message = "Sản phẩm không tồn tại." });
            return RedirectToAction("Index", "Products");
        }

        int stock = sp.TonKhos.Sum(t => t.SoLuongKhaDung);
        if (stock < 1)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { ok = false, message = "Sản phẩm hiện tạm hết hàng." });
            TempData["Error"] = "Sản phẩm hiện tạm hết hàng.";
            return RedirectToAction("Detail", "Products", new { id = productId });
        }

        var userId = AuthService.GetCurrentUserId(User);
        if (userId.HasValue && User.IsInRole("KhachHang"))
        {
            var cart = await EnsureDbCartAsync(userId.Value);
            var line = await _db.ChiTietGioHangs.FirstOrDefaultAsync(c => c.MaGioHang == cart.MaGioHang && c.MaSanPham == productId);
            if (line == null)
            {
                _db.ChiTietGioHangs.Add(new ChiTietGioHang
                {
                    MaGioHang = cart.MaGioHang,
                    MaSanPham = productId,
                    SoLuong = Math.Min(quantity, stock),
                    NgayThem = DateTime.Now
                });
            }
            else
            {
                line.SoLuong = Math.Min(line.SoLuong + quantity, stock);
            }
            cart.NgayCapNhat = DateTime.Now;
            await _db.SaveChangesAsync();
        }
        else
        {
            var sessionCart = GetSessionCart();
            sessionCart[productId] = Math.Min(sessionCart.GetValueOrDefault(productId) + quantity, stock);
            SaveSessionCart(sessionCart);
        }

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            var items = await GetCartItemsAsync();
            return Json(new { ok = true, message = $"Đã thêm \"{sp.TenSanPham}\" vào giỏ hàng.", count = items.Sum(i => i.SoLuong) });
        }

        if (buyNow) return RedirectToAction(nameof(Checkout));
        TempData["Success"] = $"Đã thêm \"{sp.TenSanPham}\" vào giỏ hàng!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
    {
        int? stockCap = null;
        string? productName = null;
        if (quantity > 0)
        {
            var sp = await _db.SanPhams
                .Include(p => p.TonKhos)
                .FirstOrDefaultAsync(p => p.MaSanPham == productId && p.TrangThai == 1);
            if (sp == null)
            {
                TempData["Error"] = "Sản phẩm không còn kinh doanh.";
                return RedirectToAction(nameof(Index));
            }
            stockCap = sp.TonKhos.Sum(t => t.SoLuongKhaDung);
            productName = sp.TenSanPham;
        }

        var userId = AuthService.GetCurrentUserId(User);
        if (userId.HasValue && User.IsInRole("KhachHang"))
        {
            var cart = await EnsureDbCartAsync(userId.Value);
            var line = await _db.ChiTietGioHangs.FirstOrDefaultAsync(c => c.MaGioHang == cart.MaGioHang && c.MaSanPham == productId);
            if (line != null)
            {
                if (quantity <= 0 || stockCap == 0)
                {
                    _db.ChiTietGioHangs.Remove(line);
                    if (stockCap == 0) TempData["Error"] = $"\"{productName}\" hiện đã hết hàng.";
                }
                else
                {
                    int maxQty = Math.Min(stockCap ?? 999, 999);
                    if (quantity > maxQty)
                        TempData["Error"] = $"\"{productName}\" chỉ còn {maxQty} sản phẩm khả dụng.";
                    line.SoLuong = Math.Min(quantity, maxQty);
                }
                await _db.SaveChangesAsync();
            }
        }
        else
        {
            var sessionCart = GetSessionCart();
            if (quantity <= 0 || stockCap == 0)
            {
                sessionCart.Remove(productId);
                if (stockCap == 0) TempData["Error"] = $"\"{productName}\" hiện đã hết hàng.";
            }
            else
            {
                int maxQty = Math.Min(stockCap ?? 999, 999);
                if (quantity > maxQty)
                    TempData["Error"] = $"\"{productName}\" chỉ còn {maxQty} sản phẩm khả dụng.";
                sessionCart[productId] = Math.Min(quantity, maxQty);
            }
            SaveSessionCart(sessionCart);
        }
        return RedirectToAction(Request.Headers["Referer"].ToString().Contains("Checkout") ? nameof(Checkout) : nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int productId)
    {
        var userId = AuthService.GetCurrentUserId(User);
        if (userId.HasValue && User.IsInRole("KhachHang"))
        {
            var cart = await EnsureDbCartAsync(userId.Value);
            var line = await _db.ChiTietGioHangs.FirstOrDefaultAsync(c => c.MaGioHang == cart.MaGioHang && c.MaSanPham == productId);
            if (line != null)
            {
                _db.ChiTietGioHangs.Remove(line);
                await _db.SaveChangesAsync();
            }
        }
        else
        {
            var sessionCart = GetSessionCart();
            sessionCart.Remove(productId);
            SaveSessionCart(sessionCart);
        }
        return RedirectToAction(Request.Headers["Referer"].ToString().Contains("Checkout") ? nameof(Checkout) : nameof(Index));
    }

    [Authorize]
    public async Task<IActionResult> Checkout()
    {
        var userId = AuthService.GetCurrentUserId(User);
        if (!userId.HasValue) return Challenge();

        // Sync any session cart items into DB cart if user is KhachHang
        if (User.IsInRole("KhachHang"))
            await SyncSessionCartToDbAsync(userId.Value);

        var items = await GetCartItemsAsync();
        if (items.Count == 0)
        {
            TempData["Error"] = "Giỏ hàng của bạn đang trống. Hãy chọn sản phẩm trước khi thanh toán.";
            return RedirectToAction("Index", "Products");
        }

        var user = await _db.NguoiDungs.FindAsync(userId.Value);
        var allAddrs = await _db.DiaChis
            .Where(d => d.MaKhachHang == userId.Value)
            .OrderByDescending(d => d.LaMacDinh)
            .ThenByDescending(d => d.NgayTao)
            .ToListAsync();

        var addrs = allAddrs
            .GroupBy(d => $"{d.TenNguoiNhan.Trim()}|{d.SdtNguoiNhan.Trim()}|{d.TinhThanh.Trim()}|{d.QuanHuyen.Trim()}|{d.PhuongXa.Trim()}|{d.DiaChiCuThe.Trim()}".ToLowerInvariant())
            .Select(g => g.First())
            .Take(3)
            .ToList();
        var defAddr = addrs.FirstOrDefault();

        var vm = new CheckoutVm
        {
            Items = items,
            SavedAddresses = addrs,
            SelectedDiaChiId = defAddr?.MaDiaChi,
            TenNguoiNhan = defAddr?.TenNguoiNhan ?? user?.HoTen ?? "",
            SdtNguoiNhan = defAddr?.SdtNguoiNhan ?? user?.SoDienThoai ?? "",
            TinhThanh = defAddr?.TinhThanh ?? "Đà Nẵng",
            QuanHuyen = defAddr?.QuanHuyen ?? "Hải Châu",
            PhuongXa = defAddr?.PhuongXa ?? "Thạch Thang",
            DiaChiCuThe = defAddr?.DiaChiCuThe ?? ""
        };
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> ValidatePromo(string code, decimal subtotal)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Json(new { ok = false, message = "Vui lòng nhập mã giảm giá." });

        var now = DateTime.Now;
        var km = await _db.KhuyenMais.FirstOrDefaultAsync(k =>
            k.MaCode == code.Trim().ToUpper() && k.HoatDong && k.NgayBatDau <= now && k.NgayKetThuc >= now);

        if (km == null)
            return Json(new { ok = false, message = "Mã giảm giá không tồn tại hoặc đã hết hạn." });

        if (km.GioiHanSuDung.HasValue && km.DaSuDung >= km.GioiHanSuDung.Value)
            return Json(new { ok = false, message = "Mã giảm giá đã hết lượt sử dụng." });

        if (subtotal < km.DonToiThieu)
            return Json(new { ok = false, message = $"Đơn tối thiểu {km.DonToiThieu:N0}đ để áp dụng mã này." });

        decimal discount = km.LoaiGiam == "PERCENT"
            ? Math.Round(subtotal * km.GiaTriGiam / 100m, 0)
            : km.GiaTriGiam;

        if (km.GiamToiDa.HasValue && discount > km.GiamToiDa.Value)
            discount = km.GiamToiDa.Value;
        if (discount > subtotal) discount = subtotal;

        return Json(new { ok = true, discount, code = km.MaCode, message = $"Áp dụng mã {km.MaCode}: giảm {discount:N0}đ!" });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutVm model)
    {
        var userId = AuthService.GetCurrentUserId(User);
        if (!userId.HasValue) return Challenge();

        if (!User.IsInRole("KhachHang"))
        {
            TempData["Error"] = "Vui lòng đăng nhập bằng tài khoản Khách hàng để đặt hàng.";
            return RedirectToAction(nameof(Checkout));
        }

        await SyncSessionCartToDbAsync(userId.Value);
        model.Items = await GetCartItemsAsync();
        model.SavedAddresses = await _db.DiaChis.Where(d => d.MaKhachHang == userId.Value).ToListAsync();

        if (model.Items.Count == 0)
        {
            TempData["Error"] = "Giỏ hàng trống.";
            return RedirectToAction("Index", "Products");
        }

        if (!ModelState.IsValid)
            return View("Checkout", model);

        int maDiaChi;
        if (model.SelectedDiaChiId.HasValue && model.SelectedDiaChiId.Value > 0 && !model.SaveAddress)
        {
            var selectedAddress = await _db.DiaChis.FirstOrDefaultAsync(d =>
                d.MaDiaChi == model.SelectedDiaChiId.Value && d.MaKhachHang == userId.Value);
            if (selectedAddress == null)
            {
                ModelState.AddModelError(nameof(model.SelectedDiaChiId), "Địa chỉ đã chọn không hợp lệ.");
                return View("Checkout", model);
            }

            maDiaChi = selectedAddress.MaDiaChi;
        }
        else
        {
            var ten = model.TenNguoiNhan.Trim();
            var sdt = model.SdtNguoiNhan.Trim();
            var tinh = model.TinhThanh.Trim();
            var quan = model.QuanHuyen.Trim();
            var phuong = model.PhuongXa.Trim();
            var cuThe = model.DiaChiCuThe.Trim();

            var existingSame = await _db.DiaChis.FirstOrDefaultAsync(d =>
                d.MaKhachHang == userId.Value &&
                d.TenNguoiNhan == ten &&
                d.SdtNguoiNhan == sdt &&
                d.TinhThanh == tinh &&
                d.QuanHuyen == quan &&
                d.PhuongXa == phuong &&
                d.DiaChiCuThe == cuThe);

            if (existingSame != null)
            {
                maDiaChi = existingSame.MaDiaChi;
            }
            else
            {
                var existingHasDefault = await _db.DiaChis.AnyAsync(d => d.MaKhachHang == userId.Value && d.LaMacDinh);
                var newAddr = new DiaChi
                {
                    MaKhachHang = userId.Value,
                    TenNguoiNhan = ten,
                    SdtNguoiNhan = sdt,
                    TinhThanh = tinh,
                    QuanHuyen = quan,
                    PhuongXa = phuong,
                    DiaChiCuThe = cuThe,
                    LaMacDinh = !existingHasDefault,
                    NgayTao = DateTime.Now
                };
                _db.DiaChis.Add(newAddr);
                await _db.SaveChangesAsync();
                maDiaChi = newAddr.MaDiaChi;
            }
        }

        try
        {
            int maDonHang = await _workflow.PlaceOrderViaProcedureAsync(
                userId.Value,
                maDiaChi,
                model.PaymentMethod,
                model.PromoCode,
                model.GhiChu,
                model.PhiVanChuyen);

            // Award loyalty points (1 point per 10,000đ)
            var kh = await _db.KhachHangs.FindAsync(userId.Value);
            var don = await _db.DonHangs.FindAsync(maDonHang);
            if (kh != null && don != null)
            {
                kh.DiemTichLuy += (int)(don.TongTien / 10000m);
                if (model.PaymentMethod != "COD")
                {
                    don.TrangThaiThanhToan = 1;
                    var tt = await _db.ThanhToans.FirstOrDefaultAsync(t => t.MaDonHang == maDonHang);
                    if (tt != null)
                    {
                        tt.TrangThai = 1;
                        tt.NgayThanhToan = DateTime.Now;
                        tt.MaGiaoDich = $"TXN{DateTime.Now:yyyyMMddHHmmss}";
                    }
                }
                await _db.SaveChangesAsync();
            }

            return RedirectToAction(nameof(OrderSuccess), new { id = maDonHang });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Checkout", model);
        }
    }

    [Authorize]
    public async Task<IActionResult> OrderSuccess(int id)
    {
        var userId = AuthService.GetCurrentUserId(User);
        var order = await _db.DonHangs
            .Include(o => o.ChiTiets)
            .FirstOrDefaultAsync(o => o.MaDonHang == id && o.MaKhachHang == userId);

        if (order == null) return NotFound();
        return View(order);
    }

    public async Task<List<CartItemVm>> GetCartItemsAsync()
    {
        var userId = AuthService.GetCurrentUserId(User);
        if (userId.HasValue && User.IsInRole("KhachHang"))
        {
            var lines = await _db.ChiTietGioHangs
                .Include(c => c.GioHang)
                .Include(c => c.SanPham!).ThenInclude(p => p.HinhAnhs)
                .Include(c => c.SanPham!).ThenInclude(p => p.TonKhos)
                .Where(c => c.GioHang != null && c.GioHang.MaKhachHang == userId.Value)
                .ToListAsync();

            return lines.Select(c => new CartItemVm
            {
                MaSanPham = c.MaSanPham,
                TenSanPham = c.SanPham?.TenSanPham ?? "",
                AnhChinh = ProductImageHelper.GetMainImage(c.SanPham, _env.WebRootPath),
                MauSac = c.SanPham?.MauSac,
                KichThuoc = c.SanPham?.ChieuDaiCm != null ? $"{c.SanPham.ChieuDaiCm:0}cm" : null,
                DonGia = c.SanPham?.GiaBanCuoi ?? 0,
                SoLuong = c.SoLuong,
                TonKhaDung = c.SanPham?.TonKhos.Sum(t => t.SoLuongKhaDung) ?? 0
            }).ToList();
        }

        var sessionCart = GetSessionCart();
        if (sessionCart.Count == 0) return new List<CartItemVm>();

        var ids = sessionCart.Keys.ToList();
        var products = await _db.SanPhams
            .Include(p => p.HinhAnhs)
            .Include(p => p.TonKhos)
            .Where(p => ids.Contains(p.MaSanPham))
            .ToListAsync();

        return products.Select(p => new CartItemVm
        {
            MaSanPham = p.MaSanPham,
            TenSanPham = p.TenSanPham,
            AnhChinh = ProductImageHelper.GetMainImage(p, _env.WebRootPath),
            MauSac = p.MauSac,
            KichThuoc = p.ChieuDaiCm != null ? $"{p.ChieuDaiCm:0}cm" : null,
            DonGia = p.GiaBanCuoi,
            SoLuong = sessionCart[p.MaSanPham],
            TonKhaDung = p.TonKhos.Sum(t => t.SoLuongKhaDung)
        }).ToList();
    }

    private async Task<GioHang> EnsureDbCartAsync(int maKhachHang)
    {
        var cart = await _db.GioHangs.FirstOrDefaultAsync(g => g.MaKhachHang == maKhachHang);
        if (cart == null)
        {
            cart = new GioHang { MaKhachHang = maKhachHang, NgayTao = DateTime.Now };
            _db.GioHangs.Add(cart);
            await _db.SaveChangesAsync();
        }
        return cart;
    }

    private async Task SyncSessionCartToDbAsync(int maKhachHang)
    {
        var sessionCart = GetSessionCart();
        if (sessionCart.Count == 0) return;

        var cart = await EnsureDbCartAsync(maKhachHang);
        foreach (var (productId, qty) in sessionCart)
        {
            var line = await _db.ChiTietGioHangs.FirstOrDefaultAsync(c => c.MaGioHang == cart.MaGioHang && c.MaSanPham == productId);
            if (line == null)
                _db.ChiTietGioHangs.Add(new ChiTietGioHang { MaGioHang = cart.MaGioHang, MaSanPham = productId, SoLuong = qty });
            else
                line.SoLuong = Math.Min(line.SoLuong + qty, 999);
        }
        await _db.SaveChangesAsync();
        HttpContext.Session.Remove(SessionCartKey);
    }

    private Dictionary<int, int> GetSessionCart()
    {
        var json = HttpContext.Session.GetString(SessionCartKey);
        return string.IsNullOrEmpty(json) ? new Dictionary<int, int>() : (JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? new Dictionary<int, int>());
    }

    private void SaveSessionCart(Dictionary<int, int> dict) =>
        HttpContext.Session.SetString(SessionCartKey, JsonSerializer.Serialize(dict));
}
