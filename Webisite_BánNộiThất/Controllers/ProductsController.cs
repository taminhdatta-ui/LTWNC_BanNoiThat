using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Models.ViewModels;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers;

public class ProductsController : Controller
{
    private readonly FurniturioDbContext _db;
    private readonly IWebHostEnvironment _env;
    private const string WishlistSessionKey = "FURNITURIO_WISHLIST";

    public ProductsController(FurniturioDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task<IActionResult> Index(string? search, string? category, string? sort, decimal? minPrice, decimal? maxPrice, bool sale = false)
    {
        var query = _db.SanPhams
            .Include(p => p.DanhMuc)
            .Include(p => p.HinhAnhs)
            .Include(p => p.DanhGias)
            .Include(p => p.TonKhos)
            .Where(p => p.TrangThai == 1);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => p.TenSanPham.Contains(term) || p.MaSKU.Contains(term) || (p.ChatLieu != null && p.ChatLieu.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.DanhMuc != null && p.DanhMuc.DuongDan == category);

        if (sale)
            query = query.Where(p => p.PhanTramGiam > 0);

        if (minPrice.HasValue)
            query = query.Where(p => p.GiaBanCuoi >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(p => p.GiaBanCuoi <= maxPrice.Value);

        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.GiaBanCuoi),
            "price_desc" => query.OrderByDescending(p => p.GiaBanCuoi),
            "discount" => query.OrderByDescending(p => p.PhanTramGiam),
            _ => query.OrderByDescending(p => p.NgayTao)
        };

        var items = await query.ToListAsync();
        var vm = new ProductCatalogVm
        {
            Search = search,
            CategorySlug = category,
            Sort = sort,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            OnlySale = sale,
            Categories = await _db.DanhMucs.Where(c => c.HoatDong).OrderBy(c => c.ThuTuHienThi).ToListAsync(),
            Products = items.Select(p => MapCard(p, _env.WebRootPath)).ToList()
        };

        return View(vm);
    }

    public async Task<IActionResult> Detail(int id)
    {
        var product = await _db.SanPhams
            .Include(p => p.DanhMuc)
            .Include(p => p.HinhAnhs.OrderByDescending(h => h.LaAnhChinh).ThenBy(h => h.ThuTuHienThi))
            .Include(p => p.DanhGias.Where(r => r.HienThi).OrderByDescending(r => r.NgayTao))
                .ThenInclude(r => r.KhachHang!)
                    .ThenInclude(k => k.NguoiDung)
            .Include(p => p.TonKhos)
            .FirstOrDefaultAsync(p => p.MaSanPham == id && p.TrangThai == 1);

        if (product == null)
            return NotFound();

        var gallery = ProductImageHelper.GetGalleryImages(product, _env.WebRootPath);
        var model3DUrl = ProductImageHelper.GetModel3DUrl(product, _env.WebRootPath);

        var related = await _db.SanPhams
            .Include(p => p.DanhMuc)
            .Include(p => p.HinhAnhs)
            .Include(p => p.DanhGias)
            .Include(p => p.TonKhos)
            .Where(p => p.TrangThai == 1 && p.MaSanPham != id)
            .OrderByDescending(p => p.MaDanhMuc == product.MaDanhMuc)
            .ThenByDescending(p => p.NgayTao)
            .Take(8)
            .ToListAsync();

        var userId = AuthService.GetCurrentUserId(User);
        bool canReview = false;
        bool alreadyReviewed = false;
        if (userId.HasValue && User.IsInRole("KhachHang"))
        {
            var hasBought = await _db.DonHangs
                .AnyAsync(o => o.MaKhachHang == userId.Value && o.TrangThaiDon == 5 && o.ChiTiets.Any(c => c.MaSanPham == id));
            alreadyReviewed = await _db.DanhGias
                .AnyAsync(r => r.MaSanPham == id && r.MaKhachHang == userId.Value);
            canReview = hasBought && !alreadyReviewed;
        }

        var visibleReviews = product.DanhGias
            .Where(r => r.HienThi)
            .OrderByDescending(r => r.NgayTao)
            .ToList();
        var starDistribution = Enumerable.Range(1, 5)
            .ToDictionary(s => s, s => visibleReviews.Count(r => r.SoSao == s));

        var wishlist = GetWishlist();
        var vm = new ProductDetailVm
        {
            Product = product,
            GalleryImages = gallery,
            Model3DUrl = model3DUrl,
            TonKhaDung = product.TonKhos.Sum(t => t.SoLuongKhaDung),
            Reviews = visibleReviews,
            SoDanhGia = visibleReviews.Count,
            SaoTrungBinh = visibleReviews.Count > 0 ? Math.Round(visibleReviews.Average(r => (double)r.SoSao), 1) : 0.0,
            StarDistribution = starDistribution,
            RelatedProducts = related.Select(p => MapCard(p, _env.WebRootPath)).ToList(),
            IsWishlisted = wishlist.Contains(id),
            CanReview = canReview,
            HasReviewed = alreadyReviewed
        };

        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = "KhachHang")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int maSanPham, byte soSao, string? binhLuan)
    {
        var userId = AuthService.GetCurrentUserId(User);
        if (!userId.HasValue) return Challenge();

        var productExists = await _db.SanPhams.AnyAsync(p => p.MaSanPham == maSanPham && p.TrangThai == 1);
        if (!productExists) return NotFound();

        var hasBought = await _db.DonHangs.AnyAsync(o =>
            o.MaKhachHang == userId.Value && o.TrangThaiDon == 5 &&
            o.ChiTiets.Any(c => c.MaSanPham == maSanPham));
        if (!hasBought)
            return Forbid();

        if (soSao < 1 || soSao > 5)
        {
            TempData["Error"] = "Số sao đánh giá không hợp lệ (chỉ từ 1 đến 5 sao).";
            return RedirectToAction(nameof(Detail), new { id = maSanPham });
        }

        var trimmedComment = binhLuan?.Trim();
        if (string.IsNullOrWhiteSpace(trimmedComment))
        {
            TempData["Error"] = "Vui lòng nhập nội dung nhận xét sản phẩm.";
            return RedirectToAction(nameof(Detail), new { id = maSanPham });
        }

        if (trimmedComment.Length > 1000)
        {
            TempData["Error"] = "Nội dung nhận xét tối đa 1000 ký tự.";
            return RedirectToAction(nameof(Detail), new { id = maSanPham });
        }

        var alreadyReviewed = await _db.DanhGias
            .AnyAsync(r => r.MaSanPham == maSanPham && r.MaKhachHang == userId.Value);
        if (alreadyReviewed)
        {
            TempData["Error"] = "Bạn đã đánh giá sản phẩm này rồi.";
            return RedirectToAction(nameof(Detail), new { id = maSanPham });
        }

        _db.DanhGias.Add(new DanhGia
        {
            MaSanPham = maSanPham,
            MaKhachHang = userId.Value,
            SoSao = soSao,
            BinhLuan = trimmedComment,
            HienThi = true,
            NgayTao = DateTime.Now
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Cảm ơn bạn đã gửi đánh giá sản phẩm!";
        return RedirectToAction(nameof(Detail), new { id = maSanPham });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ToggleWishlist(int productId)
    {
        var list = GetWishlist();
        bool added;
        if (list.Contains(productId))
        {
            list.Remove(productId);
            added = false;
        }
        else
        {
            list.Add(productId);
            added = true;
        }
        HttpContext.Session.SetString(WishlistSessionKey, JsonSerializer.Serialize(list));
        return Json(new { ok = true, added, count = list.Count });
    }

    private List<int> GetWishlist()
    {
        var json = HttpContext.Session.GetString(WishlistSessionKey);
        return string.IsNullOrEmpty(json) ? new List<int>() : (JsonSerializer.Deserialize<List<int>>(json) ?? new List<int>());
    }

    public static ProductCardVm MapCard(SanPham p) => MapCard(p, null);

    public static ProductCardVm MapCard(SanPham p, string? webRootPath) => new()
    {
        MaSanPham = p.MaSanPham,
        MaSKU = p.MaSKU,
        TenSanPham = p.TenSanPham,
        DuongDan = p.DuongDan,
        TenDanhMuc = p.DanhMuc?.TenDanhMuc ?? "",
        MoTaNgan = p.MoTa,
        ChatLieu = p.ChatLieu,
        MauSac = p.MauSac,
        KichThuoc = p.ChieuDaiCm.HasValue && p.ChieuRongCm.HasValue
            ? $"{p.ChieuRongCm:0} × {p.ChieuDaiCm:0} cm"
            : null,
        GiaBan = p.GiaBan,
        PhanTramGiam = p.PhanTramGiam,
        GiaBanCuoi = p.GiaBanCuoi,
        AnhChinh = ProductImageHelper.GetMainImage(p, webRootPath),
        SaoTrungBinh = p.DanhGias.Any(r => r.HienThi)
            ? Math.Round(p.DanhGias.Where(r => r.HienThi).Average(r => (double)r.SoSao), 1)
            : 0.0,
        SoDanhGia = p.DanhGias.Count(r => r.HienThi),
        TongKhaDung = p.TonKhos.Sum(t => t.SoLuongKhaDung)
    };
}
