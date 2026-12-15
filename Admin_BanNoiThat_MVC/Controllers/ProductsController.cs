
using Admin_BanNoiThat_MVC.Data;
using Admin_BanNoiThat_MVC.Models.Entities;
using Admin_BanNoiThat_MVC.ViewModels.Products;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;

namespace Admin_BanNoiThat_MVC.Controllers;

public class ProductsController : Controller
{
    private readonly QuanLyNoiThatContext _context;

    public ProductsController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    // GET: /Products
    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.SanPhams
            .AsNoTracking()
            .Include(x => x.MaDanhMucNavigation)
            .Include(x => x.MaNhaCungCapNavigation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(x =>
                x.TenSanPham.Contains(search) ||
                x.MaSku.Contains(search) ||
                x.DuongDan.Contains(search));
        }

        ViewBag.Search = search;
        ViewBag.Total = await _context.SanPhams.CountAsync();
        ViewBag.Active = await _context.SanPhams.CountAsync(x => x.TrangThai == 1);
        ViewBag.Inactive = await _context.SanPhams.CountAsync(x => x.TrangThai != 1);

        var products = await query
            .OrderByDescending(x => x.MaSanPham)
            .ToListAsync();

        return View(products);
    }

    // GET: /Products/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var product = await _context.SanPhams
            .AsNoTracking()
            .Include(x => x.MaDanhMucNavigation)
            .Include(x => x.MaNhaCungCapNavigation)
            .FirstOrDefaultAsync(x => x.MaSanPham == id);

        if (product == null) return NotFound();

        return View(product);
    }

    // GET: /Products/Create
    public async Task<IActionResult> Create()
    {
        var model = new ProductViewModel
        {
            BaoHanhThang = 12,
            TrangThai = 1,
            PhanTramGiam = 0
        };

        await LoadSelectLists(model);
        return View(model);
    }

    // POST: /Products/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductViewModel model)
    {
        model.DuongDan = GenerateSlug(
            string.IsNullOrWhiteSpace(model.DuongDan)
                ? model.TenSanPham
                : model.DuongDan);

        if (await _context.SanPhams.AnyAsync(x => x.MaSku == model.MaSku))
        {
            ModelState.AddModelError(nameof(model.MaSku), "Mã SKU đã tồn tại.");
        }

        if (await _context.SanPhams.AnyAsync(x => x.DuongDan == model.DuongDan))
        {
            ModelState.AddModelError(nameof(model.DuongDan), "Đường dẫn đã tồn tại.");
        }

        if (!await _context.DanhMucs.AnyAsync(x => x.MaDanhMuc == model.MaDanhMuc))
        {
            ModelState.AddModelError(nameof(model.MaDanhMuc), "Danh mục không tồn tại.");
        }

        if (model.MaNhaCungCap.HasValue &&
            !await _context.NhaCungCaps.AnyAsync(x => x.MaNhaCungCap == model.MaNhaCungCap))
        {
            ModelState.AddModelError(nameof(model.MaNhaCungCap), "Nhà cung cấp không tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            await LoadSelectLists(model);
            return View(model);
        }

        var product = new SanPham
        {
            TenSanPham = model.TenSanPham.Trim(),
            MaSku = model.MaSku.Trim(),
            DuongDan = model.DuongDan,
            MaDanhMuc = model.MaDanhMuc,
            MaNhaCungCap = model.MaNhaCungCap,
            ChatLieu = model.ChatLieu,
            MauSac = model.MauSac,
            ChieuDaiCm = model.ChieuDaiCm,
            ChieuRongCm = model.ChieuRongCm,
            ChieuCaoCm = model.ChieuCaoCm,
            CanNangKg = model.CanNangKg,
            BaoHanhThang = model.BaoHanhThang,
            GiaNhap = model.GiaNhap,
            GiaBan = model.GiaBan,
            PhanTramGiam = model.PhanTramGiam,
            TrangThai = model.TrangThai,
            MoTa = model.MoTa
        };

        _context.SanPhams.Add(product);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Thêm sản phẩm thành công.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Products/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var product = await _context.SanPhams.FindAsync(id);
        if (product == null) return NotFound();

        var model = new ProductViewModel
        {
            MaSanPham = product.MaSanPham,
            TenSanPham = product.TenSanPham,
            MaSku = product.MaSku,
            DuongDan = product.DuongDan,
            MaDanhMuc = product.MaDanhMuc,
            MaNhaCungCap = product.MaNhaCungCap,
            ChatLieu = product.ChatLieu,
            MauSac = product.MauSac,
            ChieuDaiCm = product.ChieuDaiCm,
            ChieuRongCm = product.ChieuRongCm,
            ChieuCaoCm = product.ChieuCaoCm,
            CanNangKg = product.CanNangKg,
            BaoHanhThang = product.BaoHanhThang,
            GiaNhap = product.GiaNhap,
            GiaBan = product.GiaBan,
            PhanTramGiam = product.PhanTramGiam,
            TrangThai = product.TrangThai,
            MoTa = product.MoTa
        };

        await LoadSelectLists(model);
        return View(model);
    }

    // POST: /Products/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductViewModel model)
    {
        if (id != model.MaSanPham) return NotFound();

        var product = await _context.SanPhams.FindAsync(id);
        if (product == null) return NotFound();

        model.DuongDan = GenerateSlug(
            string.IsNullOrWhiteSpace(model.DuongDan)
                ? model.TenSanPham
                : model.DuongDan);

        if (await _context.SanPhams.AnyAsync(
            x => x.MaSku == model.MaSku && x.MaSanPham != id))
        {
            ModelState.AddModelError(nameof(model.MaSku), "Mã SKU đã được sử dụng.");
        }

        if (await _context.SanPhams.AnyAsync(
            x => x.DuongDan == model.DuongDan && x.MaSanPham != id))
        {
            ModelState.AddModelError(nameof(model.DuongDan), "Đường dẫn đã được sử dụng.");
        }

        if (!await _context.DanhMucs.AnyAsync(x => x.MaDanhMuc == model.MaDanhMuc))
        {
            ModelState.AddModelError(nameof(model.MaDanhMuc), "Danh mục không tồn tại.");
        }

        if (model.MaNhaCungCap.HasValue &&
            !await _context.NhaCungCaps.AnyAsync(x => x.MaNhaCungCap == model.MaNhaCungCap))
        {
            ModelState.AddModelError(nameof(model.MaNhaCungCap), "Nhà cung cấp không tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            await LoadSelectLists(model);
            return View(model);
        }

        product.TenSanPham = model.TenSanPham.Trim();
        product.MaSku = model.MaSku.Trim();
        product.DuongDan = model.DuongDan;
        product.MaDanhMuc = model.MaDanhMuc;
        product.MaNhaCungCap = model.MaNhaCungCap;
        product.ChatLieu = model.ChatLieu;
        product.MauSac = model.MauSac;
        product.ChieuDaiCm = model.ChieuDaiCm;
        product.ChieuRongCm = model.ChieuRongCm;
        product.ChieuCaoCm = model.ChieuCaoCm;
        product.CanNangKg = model.CanNangKg;
        product.BaoHanhThang = model.BaoHanhThang;
        product.GiaNhap = model.GiaNhap;
        product.GiaBan = model.GiaBan;
        product.PhanTramGiam = model.PhanTramGiam;
        product.TrangThai = model.TrangThai;
        product.MoTa = model.MoTa;
        product.NgayCapNhat = DateTime.Now;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Cập nhật sản phẩm thành công.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Products/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var product = await _context.SanPhams
            .AsNoTracking()
            .Include(x => x.MaDanhMucNavigation)
            .FirstOrDefaultAsync(x => x.MaSanPham == id);

        if (product == null) return NotFound();

        ViewBag.HasOrderDetails = await _context.ChiTietDonHangs
            .AnyAsync(x => x.MaSanPham == id);

        ViewBag.HasCartDetails = await _context.ChiTietGioHangs
            .AnyAsync(x => x.MaSanPham == id);

        ViewBag.HasStock = await _context.TonKhos
            .AnyAsync(x => x.MaSanPham == id);

        ViewBag.HasOtherReferences =
            await _context.ChiTietPhieuNhaps.AnyAsync(x => x.MaSanPham == id) ||
            await _context.ChiTietPhieuXuats.AnyAsync(x => x.MaSanPham == id) ||
            await _context.DanhGia.AnyAsync(x => x.MaSanPham == id) ||
            await _context.LichSuTonKhos.AnyAsync(x => x.MaSanPham == id);

        return View(product);
    }

    // POST: /Products/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var product = await _context.SanPhams.FindAsync(id);
        if (product == null) return NotFound();

        bool hasReferences =
            await _context.ChiTietDonHangs.AnyAsync(x => x.MaSanPham == id) ||
            await _context.ChiTietGioHangs.AnyAsync(x => x.MaSanPham == id) ||
            await _context.TonKhos.AnyAsync(x => x.MaSanPham == id) ||
            await _context.ChiTietPhieuNhaps.AnyAsync(x => x.MaSanPham == id) ||
            await _context.ChiTietPhieuXuats.AnyAsync(x => x.MaSanPham == id) ||
            await _context.DanhGia.AnyAsync(x => x.MaSanPham == id) ||
            await _context.LichSuTonKhos.AnyAsync(x => x.MaSanPham == id);

        if (hasReferences)
        {
            TempData["Error"] =
                "Không thể xóa sản phẩm vì đang có dữ liệu đơn hàng, giỏ hàng, kho hoặc lịch sử liên quan.";
            return RedirectToAction(nameof(Index));
        }

        _context.SanPhams.Remove(product);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Xóa sản phẩm thành công.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadSelectLists(ProductViewModel model)
    {
        model.DanhSachDanhMuc = await _context.DanhMucs
            .AsNoTracking()
            .OrderBy(x => x.ThuTuHienThi)
            .Select(x => new SelectListItem
            {
                Value = x.MaDanhMuc.ToString(),
                Text = x.TenDanhMuc,
                Selected = x.MaDanhMuc == model.MaDanhMuc
            })
            .ToListAsync();

        model.DanhSachNhaCungCap = await _context.NhaCungCaps
            .AsNoTracking()
            .OrderBy(x => x.MaNhaCungCap)
            .Select(x => new SelectListItem
            {
                Value = x.MaNhaCungCap.ToString(),
                Text = EF.Property<string>(x, "TenNhaCungCap"),
                Selected = x.MaNhaCungCap == model.MaNhaCungCap
            })
            .ToListAsync();

        model.DanhSachNhaCungCap.Insert(0, new SelectListItem
        {
            Value = "",
            Text = "-- Không chọn nhà cung cấp --"
        });
    }

    private static string GenerateSlug(string text)
    {
        text = (text ?? string.Empty).Trim().ToLowerInvariant();

        string normalized = text.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder();

        foreach (char c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(c);
        }

        return builder.ToString()
            .Normalize(NormalizationForm.FormC)
            .Replace('đ', 'd')
            .Replace('Đ', 'd')
            .Replace(" ", "-")
            .Trim('-');
    }
}
