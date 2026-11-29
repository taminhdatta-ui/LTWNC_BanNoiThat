using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models;
using Website_BánNộiThất.Models.ViewModels;

namespace Website_BánNộiThất.Controllers;

public class HomeController : Controller
{
    private readonly FurniturioDbContext _db;

    public HomeController(FurniturioDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var categories = await _db.DanhMucs
            .Where(c => c.HoatDong)
            .OrderBy(c => c.ThuTuHienThi)
            .ToListAsync();

        var products = await _db.SanPhams
            .Include(p => p.DanhMuc)
            .Include(p => p.HinhAnhs)
            .Include(p => p.DanhGias)
            .Include(p => p.TonKhos)
            .Where(p => p.TrangThai == 1)
            .OrderByDescending(p => p.PhanTramGiam)
            .ThenByDescending(p => p.NgayTao)
            .Take(8)
            .ToListAsync();

        var cards = products.Select(p => new ProductCardVm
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
            AnhChinh = p.HinhAnhs.FirstOrDefault(h => h.LaAnhChinh)?.DuongDanAnh
                       ?? p.HinhAnhs.FirstOrDefault()?.DuongDanAnh
                       ?? $"/images/products/{p.MaSKU}.jpg",
            SaoTrungBinh = p.DanhGias.Any(r => r.HienThi)
                ? Math.Round(p.DanhGias.Where(r => r.HienThi).Average(r => (double)r.SoSao), 1)
                : 5.0,
            SoDanhGia = p.DanhGias.Count(r => r.HienThi),
            TongKhaDung = p.TonKhos.Sum(t => t.SoLuongKhaDung)
        }).ToList();

        var vm = new HomeViewModel
        {
            PopularCategories = categories,
            FeaturedProducts = cards,
            HeroHotspotProducts = cards.Take(4).ToList()
        };
        return View(vm);
    }

    public IActionResult Privacy() => View();
    public IActionResult InteriorDesign() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
