using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Website_BánNộiThất.Data;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Models.ViewModels;
using Website_BánNộiThất.Services;

namespace Website_BánNộiThất.Controllers;

[Authorize(Roles = "QuanTri")]
public class AdminController : Controller
{
    private readonly FurniturioDbContext _db;
    private readonly AuthService _auth;
    private readonly OrderWorkflowService _workflow;
    private readonly IWebHostEnvironment _env;

    public AdminController(FurniturioDbContext db, AuthService auth, OrderWorkflowService workflow, IWebHostEnvironment env)
    {
        _db = db;
        _auth = auth;
        _workflow = workflow;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        var orders = await _db.DonHangs
            .Include(o => o.KhachHang!).ThenInclude(k => k.NguoiDung)
            .Include(o => o.ChiTiets)
            .OrderByDescending(o => o.NgayTao)
            .ToListAsync();

        var completedOrders = orders.Where(o => o.TrangThaiDon == 5).ToList();
        var topProducts = await _db.ChiTietDonHangs
            .Include(c => c.SanPham!).ThenInclude(p => p.DanhMuc)
            .Include(c => c.SanPham!).ThenInclude(p => p.HinhAnhs)
            .GroupBy(c => c.MaSanPham)
            .Select(g => new TopProductVm
            {
                MaSanPham = g.Key,
                TenSanPham = g.First().TenSanPham,
                TenDanhMuc = g.First().SanPham != null && g.First().SanPham!.DanhMuc != null ? g.First().SanPham!.DanhMuc!.TenDanhMuc : "",
                AnhChinh = g.First().SanPham != null && g.First().SanPham!.HinhAnhs.Any(h => h.LaAnhChinh)
                    ? g.First().SanPham!.HinhAnhs.First(h => h.LaAnhChinh).DuongDanAnh
                    : $"/images/products/{(g.First().SanPham != null ? g.First().SanPham!.MaSKU : "SF-001")}.jpg",
                SoLuongBan = g.Sum(x => x.SoLuong),
                DoanhThu = g.Sum(x => x.SoLuong * x.DonGia)
            })
            .OrderByDescending(t => t.SoLuongBan)
            .Take(5)
            .ToListAsync();

        var lowStocks = await _db.TonKhos
            .Include(t => t.SanPham!).ThenInclude(p => p.HinhAnhs)
            .Where(t => t.SoLuongKhaDung <= t.MucTonToiThieu)
            .Select(t => new LowStockVm
            {
                MaSanPham = t.MaSanPham,
                MaSKU = t.SanPham!.MaSKU,
                TenSanPham = t.SanPham.TenSanPham,
                AnhChinh = t.SanPham.HinhAnhs.FirstOrDefault(h => h.LaAnhChinh) != null
                    ? t.SanPham.HinhAnhs.FirstOrDefault(h => h.LaAnhChinh)!.DuongDanAnh
                    : $"/images/products/{t.SanPham.MaSKU}.jpg",
                SoLuongKhaDung = t.SoLuongKhaDung,
                MucTonToiThieu = t.MucTonToiThieu
            })
            .ToListAsync();

        foreach (var tp in topProducts)
            tp.AnhChinh = ProductImageHelper.ResolveUrl(tp.AnhChinh, _env.WebRootPath);

        foreach (var ls in lowStocks)
            ls.AnhChinh = ProductImageHelper.ResolveUrl(ls.AnhChinh, _env.WebRootPath);

        var revenueSeries = Enumerable.Range(0, 7).Select(offset =>
        {
            var d = DateTime.Today.AddDays(-6 + offset);
            var sum = orders.Where(o => o.NgayTao.Date == d && o.TrangThaiDon != 6).Sum(o => o.TongTien);
            return new RevenuePointVm { Label = d.ToString("dd/MM"), Revenue = sum };
        }).ToList();

        var vm = new AdminDashboardVm
        {
            TotalOrders = orders.Count,
            TotalRevenue = completedOrders.Sum(o => o.TongTien),
            TotalCustomers = await _db.KhachHangs.CountAsync(),
            TotalProducts = await _db.SanPhams.CountAsync(),
            PendingOrdersCount = orders.Count(o => o.TrangThaiDon == 0),
            RecentOrders = orders.Take(6).ToList(),
            TopProducts = topProducts,
            LowStocks = lowStocks,
            StatusDistribution = new Dictionary<string, int>
            {
                ["Hoàn thành"] = orders.Count(o => o.TrangThaiDon == 5),
                ["Đang giao"] = orders.Count(o => o.TrangThaiDon == 4),
                ["Chờ xử lý"] = orders.Count(o => o.TrangThaiDon is 0 or 1 or 2 or 3),
                ["Đã hủy"] = orders.Count(o => o.TrangThaiDon is 6 or 7)
            },
            RevenueSeries = revenueSeries
        };

        ViewBag.PendingBadge = vm.PendingOrdersCount;
        return View(vm);
    }

    public async Task<IActionResult> Products(string? search, int? categoryId, byte? status, string? stockFilter)
    {
        var all = await _db.SanPhams
            .Include(p => p.DanhMuc)
            .Include(p => p.NhaCungCap)
            .Include(p => p.HinhAnhs)
            .Include(p => p.TonKhos)
            .OrderByDescending(p => p.NgayTao)
            .ToListAsync();

        IEnumerable<SanPham> filtered = all;
        if (!string.IsNullOrWhiteSpace(search))
            filtered = filtered.Where(p => p.TenSanPham.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) || p.MaSKU.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));
        if (categoryId.HasValue)
            filtered = filtered.Where(p => p.MaDanhMuc == categoryId.Value);
        if (status.HasValue)
            filtered = filtered.Where(p => p.TrangThai == status.Value);
        if (stockFilter == "low")
            filtered = filtered.Where(p => p.TonKhos.Sum(t => t.SoLuongKhaDung) <= 5);
        else if (stockFilter == "out")
            filtered = filtered.Where(p => p.TonKhos.Sum(t => t.SoLuongKhaDung) == 0);

        ViewBag.AllCount = all.Count;
        ViewBag.ActiveCount = all.Count(p => p.TrangThai == 1);
        ViewBag.StoppedCount = all.Count(p => p.TrangThai != 1);
        ViewBag.LowStockCount = all.Count(p => p.TonKhos.Sum(t => t.SoLuongKhaDung) <= 5);
        ViewBag.Categories = await _db.DanhMucs.OrderBy(c => c.ThuTuHienThi).ToListAsync();
        ViewBag.Suppliers = await _db.NhaCungCaps.Where(n => n.HoatDong).ToListAsync();
        ViewBag.Search = search;
        ViewBag.CategoryId = categoryId;
        ViewBag.Status = status;
        ViewBag.StockFilter = stockFilter;
        ViewBag.WebRootPath = _env.WebRootPath;

        return View(filtered.ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProduct(
        int? maSanPham, int maDanhMuc, int? maNhaCungCap, string maSKU, string tenSanPham,
        string? chatLieu, string? mauSac, decimal giaNhap, decimal giaBan, decimal phanTramGiam,
        byte trangThai, int soLuongTon, string? moTa, string? anhUrl)
    {
        var normalizedSku = maSKU.Trim();
        int editId = maSanPham ?? 0;
        if (await _db.SanPhams.AnyAsync(p => p.MaSKU == normalizedSku && p.MaSanPham != editId))
        {
            TempData["Error"] = $"Mã SKU \"{normalizedSku}\" đã tồn tại trong hệ thống.";
            return RedirectToAction(nameof(Products));
        }

        if (maSanPham.HasValue && maSanPham.Value > 0)
        {
            var sp = await _db.SanPhams.Include(p => p.HinhAnhs).Include(p => p.TonKhos).FirstOrDefaultAsync(p => p.MaSanPham == maSanPham.Value);
            if (sp == null) return NotFound();

            sp.MaDanhMuc = maDanhMuc;
            sp.MaNhaCungCap = maNhaCungCap;
            sp.MaSKU = maSKU.Trim();
            sp.TenSanPham = tenSanPham.Trim();
            sp.ChatLieu = chatLieu?.Trim();
            sp.MauSac = mauSac?.Trim();
            sp.GiaNhap = giaNhap;
            sp.GiaBan = giaBan;
            sp.PhanTramGiam = phanTramGiam;
            sp.TrangThai = trangThai;
            sp.MoTa = moTa?.Trim();
            sp.NgayCapNhat = DateTime.Now;

            if (!string.IsNullOrWhiteSpace(anhUrl))
            {
                var mainImg = sp.HinhAnhs.FirstOrDefault(h => h.LaAnhChinh);
                if (mainImg != null) mainImg.DuongDanAnh = anhUrl.Trim();
                else _db.HinhAnhSanPhams.Add(new HinhAnhSanPham { MaSanPham = sp.MaSanPham, DuongDanAnh = anhUrl.Trim(), LaAnhChinh = true });
            }
            var tk = sp.TonKhos.FirstOrDefault();
            if (tk != null) { tk.SoLuongTon = Math.Max(tk.SoLuongGiuCho, soLuongTon); tk.NgayCapNhat = DateTime.Now; }

            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã cập nhật sản phẩm \"{sp.TenSanPham}\".";
        }
        else
        {
            var slug = $"{maSKU.Trim().ToLower()}-{DateTime.Now:HHmmss}";
            var sp = new SanPham
            {
                MaDanhMuc = maDanhMuc,
                MaNhaCungCap = maNhaCungCap,
                MaSKU = maSKU.Trim(),
                TenSanPham = tenSanPham.Trim(),
                DuongDan = slug,
                ChatLieu = chatLieu?.Trim(),
                MauSac = mauSac?.Trim(),
                GiaNhap = giaNhap,
                GiaBan = giaBan,
                PhanTramGiam = phanTramGiam,
                TrangThai = trangThai,
                MoTa = moTa?.Trim(),
                NgayTao = DateTime.Now
            };
            _db.SanPhams.Add(sp);
            await _db.SaveChangesAsync();

            var defaultImg = string.IsNullOrWhiteSpace(anhUrl)
                ? ProductImageHelper.ResolveUrl($"/images/products/{sp.MaSKU}.jpg", _env.WebRootPath)
                : anhUrl.Trim();
            _db.HinhAnhSanPhams.Add(new HinhAnhSanPham
            {
                MaSanPham = sp.MaSanPham,
                DuongDanAnh = defaultImg,
                LaAnhChinh = true
            });
            var khoId = await _db.Khos.Select(k => k.MaKho).FirstOrDefaultAsync();
            if (khoId > 0)
            {
                _db.TonKhos.Add(new TonKho { MaKho = khoId, MaSanPham = sp.MaSanPham, SoLuongTon = soLuongTon, MucTonToiThieu = 5 });
            }
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã thêm sản phẩm mới \"{sp.TenSanPham}\".";
        }
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleProductStatus(int id)
    {
        var sp = await _db.SanPhams.FindAsync(id);
        if (sp != null)
        {
            sp.TrangThai = sp.TrangThai == 1 ? (byte)2 : (byte)1;
            sp.NgayCapNhat = DateTime.Now;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã đổi trạng thái sản phẩm \"{sp.TenSanPham}\".";
        }
        return RedirectToAction(nameof(Products));
    }

    public async Task<IActionResult> Categories(string? search, bool? active)
    {
        var all = await _db.DanhMucs
            .Include(c => c.DanhMucCha)
            .Include(c => c.SanPhams)
            .OrderBy(c => c.ThuTuHienThi)
            .ToListAsync();

        IEnumerable<DanhMuc> filtered = all;
        if (!string.IsNullOrWhiteSpace(search))
            filtered = filtered.Where(c => c.TenDanhMuc.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) || c.DuongDan.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));
        if (active.HasValue)
            filtered = filtered.Where(c => c.HoatDong == active.Value);

        ViewBag.AllCategories = all;
        ViewBag.Search = search;
        ViewBag.Active = active;
        return View(filtered.ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCategory(int? maDanhMuc, int? maDanhMucCha, string tenDanhMuc, string duongDan, string? moTa, string? duongDanAnh, int thuTuHienThi, bool hoatDong)
    {
        if (maDanhMuc.HasValue && maDanhMuc.Value > 0)
        {
            var c = await _db.DanhMucs.FindAsync(maDanhMuc.Value);
            if (c != null)
            {
                c.MaDanhMucCha = maDanhMucCha == c.MaDanhMuc ? null : maDanhMucCha;
                c.TenDanhMuc = tenDanhMuc.Trim();
                c.DuongDan = duongDan.Trim().ToLower();
                c.MoTa = moTa?.Trim();
                if (!string.IsNullOrWhiteSpace(duongDanAnh)) c.DuongDanAnh = duongDanAnh.Trim();
                c.ThuTuHienThi = thuTuHienThi;
                c.HoatDong = hoatDong;
                await _db.SaveChangesAsync();
                TempData["Success"] = "Đã cập nhật danh mục.";
            }
        }
        else
        {
            _db.DanhMucs.Add(new DanhMuc
            {
                MaDanhMucCha = maDanhMucCha,
                TenDanhMuc = tenDanhMuc.Trim(),
                DuongDan = duongDan.Trim().ToLower(),
                MoTa = moTa?.Trim(),
                DuongDanAnh = string.IsNullOrWhiteSpace(duongDanAnh) ? "/images/site/cat-ghe.png" : duongDanAnh.Trim(),
                ThuTuHienThi = thuTuHienThi,
                HoatDong = hoatDong
            });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã thêm danh mục mới.";
        }
        return RedirectToAction(nameof(Categories));
    }

    public async Task<IActionResult> Orders(string? search, byte? status, string? paymentMethod, byte? paymentStatus)
    {
        var all = await _db.DonHangs
            .Include(o => o.KhachHang!).ThenInclude(k => k.NguoiDung)
            .Include(o => o.ChiTiets).ThenInclude(c => c.SanPham!).ThenInclude(p => p.HinhAnhs)
            .Include(o => o.GiaoHang!).ThenInclude(g => g.NhanVienGiao!).ThenInclude(nv => nv.NguoiDung)
            .OrderByDescending(o => o.NgayTao)
            .ToListAsync();

        IEnumerable<DonHang> filtered = all;
        if (!string.IsNullOrWhiteSpace(search))
            filtered = filtered.Where(o =>
                o.SoDonHang.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) ||
                o.TenNguoiNhan.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) ||
                o.SdtNguoiNhan.Contains(search.Trim()));
        if (status.HasValue) filtered = filtered.Where(o => o.TrangThaiDon == status.Value);
        if (!string.IsNullOrWhiteSpace(paymentMethod)) filtered = filtered.Where(o => o.PhuongThucThanhToan == paymentMethod);
        if (paymentStatus.HasValue) filtered = filtered.Where(o => o.TrangThaiThanhToan == paymentStatus.Value);

        ViewBag.TotalCount = all.Count;
        ViewBag.PendingCount = all.Count(o => o.TrangThaiDon == 0);
        ViewBag.ProcessingCount = all.Count(o => o.TrangThaiDon is 1 or 2 or 3);
        ViewBag.CompletedCount = all.Count(o => o.TrangThaiDon == 5);
        ViewBag.Shippers = await _db.NhanVienGiaoHangs.Include(nv => nv.NguoiDung).ToListAsync();
        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.PaymentMethod = paymentMethod;
        ViewBag.PaymentStatus = paymentStatus;
        return View(filtered.ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(int maDonHang, byte trangThaiMoi, string? ghiChu)
    {
        var userId = AuthService.GetCurrentUserId(User)!.Value;
        try
        {
            await _workflow.UpdateOrderStatusViaProcedureAsync(maDonHang, trangThaiMoi, userId, ghiChu);
            TempData["Success"] = "Đã cập nhật trạng thái đơn hàng.";
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignShipper(int maDonHang, int maNhanVienGiao, DateOnly? ngayGiaoDuKien)
    {
        var adminId = AuthService.GetCurrentUserId(User)!.Value;
        var order = await _db.DonHangs.Include(o => o.GiaoHang).FirstOrDefaultAsync(o => o.MaDonHang == maDonHang);
        if (order == null) return NotFound();

        if (order.GiaoHang == null)
        {
            var gh = new GiaoHang
            {
                MaDonHang = maDonHang,
                MaNhanVienGiao = maNhanVienGiao,
                NguoiPhanCong = adminId,
                TrangThai = 1,
                NgayPhanCong = DateTime.Now,
                NgayGiaoDuKien = ngayGiaoDuKien ?? DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
                TienThuHo = order.PhuongThucThanhToan == "COD" && order.TrangThaiThanhToan == 0 ? order.TongTien : 0,
                DaThuHo = false,
                NgayTao = DateTime.Now
            };
            _db.GiaoHangs.Add(gh);
            await _db.SaveChangesAsync();

            _db.NhatKyGiaoHangs.Add(new NhatKyGiaoHang
            {
                MaGiaoHang = gh.MaGiaoHang,
                TrangThai = 1,
                GhiChu = "Admin phân công nhân viên giao hàng",
                NguoiTao = adminId,
                NgayTao = DateTime.Now
            });
            await _db.SaveChangesAsync();
        }
        else
        {
            order.GiaoHang.MaNhanVienGiao = maNhanVienGiao;
            order.GiaoHang.NguoiPhanCong = adminId;
            order.GiaoHang.NgayPhanCong = DateTime.Now;
            if (order.GiaoHang.TrangThai == 0) order.GiaoHang.TrangThai = 1;
            await _db.SaveChangesAsync();
        }

        TempData["Success"] = $"Đã phân công giao hàng cho đơn #{order.SoDonHang}.";
        return RedirectToAction(nameof(Orders));
    }

    public async Task<IActionResult> Reports(string mode = "day")
    {
        var orders = await _db.DonHangs.Include(o => o.ChiTiets).ThenInclude(c => c.SanPham!).ThenInclude(p => p.DanhMuc).ToListAsync();
        var validOrders = orders.Where(o => o.TrangThaiDon != 6).ToList();
        var completed = orders.Where(o => o.TrangThaiDon == 5).ToList();

        var catRev = validOrders.SelectMany(o => o.ChiTiets)
            .GroupBy(c => c.SanPham?.DanhMuc?.TenDanhMuc ?? "Khác")
            .Select(g => new { Cat = g.Key, Rev = g.Sum(x => x.ThanhTien) })
            .OrderByDescending(x => x.Rev)
            .ToList();
        decimal totalCatRev = Math.Max(1m, catRev.Sum(x => x.Rev));

        var vm = new AdminDashboardVm
        {
            TotalOrders = orders.Count,
            TotalRevenue = completed.Sum(o => o.TongTien),
            TotalCustomers = await _db.KhachHangs.CountAsync(),
            TotalProducts = await _db.SanPhams.CountAsync(),
            StatusDistribution = new Dictionary<string, int>
            {
                ["Hoàn thành"] = orders.Count(o => o.TrangThaiDon == 5),
                ["Đang giao"] = orders.Count(o => o.TrangThaiDon == 4),
                ["Chờ xử lý"] = orders.Count(o => o.TrangThaiDon is 0 or 1 or 2 or 3),
                ["Đã hủy"] = orders.Count(o => o.TrangThaiDon is 6 or 7)
            },
            TopProducts = validOrders.SelectMany(o => o.ChiTiets)
                .GroupBy(c => c.MaSanPham)
                .Select(g => new TopProductVm
                {
                    MaSanPham = g.Key,
                    TenSanPham = g.First().TenSanPham,
                    TenDanhMuc = g.First().SanPham?.DanhMuc?.TenDanhMuc ?? "",
                    SoLuongBan = g.Sum(x => x.SoLuong),
                    DoanhThu = g.Sum(x => x.ThanhTien)
                })
                .OrderByDescending(x => x.SoLuongBan)
                .Take(5)
                .ToList(),
            CategoryRevenues = catRev.Select(x => new CategoryRevenueVm
            {
                TenDanhMuc = x.Cat,
                DoanhThu = x.Rev,
                Percentage = (int)Math.Round(x.Rev * 100m / totalCatRev)
            }).ToList(),
            RevenueSeries = Enumerable.Range(0, 7).Select(i =>
            {
                var d = DateTime.Today.AddDays(-6 + i);
                return new RevenuePointVm { Label = d.ToString("dd/MM"), Revenue = validOrders.Where(o => o.NgayTao.Date == d).Sum(o => o.TongTien) };
            }).ToList()
        };

        ViewBag.Mode = mode;
        ViewBag.AvgOrderValue = completed.Count > 0 ? completed.Average(o => o.TongTien) : 0m;
        ViewBag.CompletionRate = orders.Count > 0 ? Math.Round(completed.Count * 100.0 / orders.Count, 1) : 0;
        ViewBag.CodCount = validOrders.Count(o => o.PhuongThucThanhToan == "COD");
        ViewBag.OnlineCount = validOrders.Count(o => o.PhuongThucThanhToan != "COD");
        return View(vm);
    }

    public async Task<IActionResult> ExportOrdersCsv()
    {
        var orders = await _db.DonHangs.OrderByDescending(o => o.NgayTao).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("MaDonHang,NguoiNhan,SoDienThoai,DiaChi,TongTien,ThanhToan,TrangThai,NgayTao");
        foreach (var o in orders)
        {
            sb.AppendLine($"\"{o.SoDonHang}\",\"{o.TenNguoiNhan}\",\"{o.SdtNguoiNhan}\",\"{o.DiaChiGiaoHang.Replace("\"", "'")}\",{o.TongTien},{o.PhuongThucThanhToan},\"{OrderWorkflowService.GetOrderStatusLabel(o.TrangThaiDon)}\",\"{o.NgayTao:yyyy-MM-dd HH:mm}\"");
        }
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(), "text/csv", $"BaoCao_DonHang_{DateTime.Now:yyyyMMdd}.csv");
    }

    public async Task<IActionResult> Users(string? search, int? roleId, byte? status)
    {
        var all = await _db.NguoiDungs.Include(u => u.VaiTro).OrderByDescending(u => u.NgayTao).ToListAsync();
        IEnumerable<NguoiDung> filtered = all;
        if (!string.IsNullOrWhiteSpace(search))
            filtered = filtered.Where(u => u.HoTen.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) || u.Email.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) || u.SoDienThoai.Contains(search.Trim()));
        if (roleId.HasValue) filtered = filtered.Where(u => u.MaVaiTro == roleId.Value);
        if (status.HasValue) filtered = filtered.Where(u => u.TrangThai == status.Value);

        ViewBag.TotalUsers = all.Count;
        ViewBag.CustomerCount = all.Count(u => u.VaiTro?.TenVaiTro == "KhachHang");
        ViewBag.StaffCount = all.Count(u => u.VaiTro?.TenVaiTro is "NhanVienKho" or "NhanVienGiaoHang" or "QuanTri");
        ViewBag.LockedCount = all.Count(u => u.TrangThai == 0);
        ViewBag.Roles = await _db.VaiTros.ToListAsync();
        ViewBag.Search = search;
        ViewBag.RoleId = roleId;
        ViewBag.Status = status;
        return View(filtered.ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(string hoTen, string email, string soDienThoai, int maVaiTro, string password)
    {
        email = email.Trim().ToLowerInvariant();
        if (await _db.NguoiDungs.AnyAsync(u => u.Email == email || u.SoDienThoai == soDienThoai.Trim()))
        {
            TempData["Error"] = "Email hoặc số điện thoại đã tồn tại.";
            return RedirectToAction(nameof(Users));
        }
        var role = await _db.VaiTros.FindAsync(maVaiTro);
        if (role == null) return RedirectToAction(nameof(Users));

        var user = new NguoiDung
        {
            MaVaiTro = maVaiTro,
            Email = email,
            HoTen = hoTen.Trim(),
            SoDienThoai = soDienThoai.Trim(),
            TrangThai = 1,
            NgayTao = DateTime.Now
        };
        user.MatKhauMaHoa = _auth.HashPassword(user, string.IsNullOrWhiteSpace(password) ? "123456" : password);
        _db.NguoiDungs.Add(user);
        await _db.SaveChangesAsync();

        if (role.TenVaiTro == "KhachHang")
        {
            _db.KhachHangs.Add(new KhachHang { MaNguoiDung = user.MaNguoiDung });
            await _db.SaveChangesAsync();
            _db.GioHangs.Add(new GioHang { MaKhachHang = user.MaNguoiDung });
        }
        else if (role.TenVaiTro == "NhanVienKho")
        {
            var khoId = await _db.Khos.Select(k => k.MaKho).FirstAsync();
            _db.NhanVienKhos.Add(new NhanVienKho { MaNguoiDung = user.MaNguoiDung, MaNhanVien = $"WHS{user.MaNguoiDung:000}", MaKho = khoId, ChucVu = "Nhân viên kho" });
        }
        else if (role.TenVaiTro == "NhanVienGiaoHang")
        {
            _db.NhanVienGiaoHangs.Add(new NhanVienGiaoHang { MaNguoiDung = user.MaNguoiDung, MaNhanVien = $"SHP{user.MaNguoiDung:000}", LoaiXe = "Xe tải nhỏ" });
        }
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã tạo tài khoản {user.Email} ({role.MoTa}).";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserLock(int id)
    {
        var currentUserId = AuthService.GetCurrentUserId(User);
        if (currentUserId == id)
        {
            TempData["Error"] = "Không thể tự khóa tài khoản quản trị đang đăng nhập.";
            return RedirectToAction(nameof(Users));
        }

        var user = await _db.NguoiDungs.FindAsync(id);
        if (user != null)
        {
            user.TrangThai = user.TrangThai == 1 ? (byte)0 : (byte)1;
            user.NgayCapNhat = DateTime.Now;
            await _db.SaveChangesAsync();
            TempData["Success"] = user.TrangThai == 1 ? $"Đã mở khóa {user.Email}." : $"Đã khóa tài khoản {user.Email}.";
        }
        return RedirectToAction(nameof(Users));
    }

    public async Task<IActionResult> Roles(int? roleId)
    {
        var roles = await _db.VaiTros.Include(r => r.NguoiDungs).ToListAsync();
        ViewBag.SelectedRoleId = roleId ?? roles.FirstOrDefault(r => r.TenVaiTro == "NhanVienKho")?.MaVaiTro ?? roles.FirstOrDefault()?.MaVaiTro ?? 1;
        ViewBag.TotalUsers = await _db.NguoiDungs.CountAsync();
        ViewBag.CustomerCount = await _db.KhachHangs.CountAsync();
        ViewBag.LockedCount = await _db.NguoiDungs.CountAsync(u => u.TrangThai == 0);
        return View(roles);
    }

    public async Task<IActionResult> Promotions()
    {
        ViewBag.Promos = await _db.KhuyenMais.OrderByDescending(k => k.MaKhuyenMai).ToListAsync();
        ViewBag.Reviews = await _db.DanhGias
            .Include(r => r.SanPham)
            .Include(r => r.KhachHang!).ThenInclude(k => k.NguoiDung)
            .OrderByDescending(r => r.NgayTao)
            .ToListAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePromo(string maCode, string moTa, string loaiGiam, decimal giaTriGiam, decimal? giamToiDa, decimal donToiThieu, DateTime ngayKetThuc)
    {
        _db.KhuyenMais.Add(new KhuyenMai
        {
            MaCode = maCode.Trim().ToUpper(),
            MoTa = moTa?.Trim(),
            LoaiGiam = loaiGiam,
            GiaTriGiam = giaTriGiam,
            GiamToiDa = giamToiDa,
            DonToiThieu = donToiThieu,
            NgayBatDau = DateTime.Now.AddMinutes(-5),
            NgayKetThuc = ngayKetThuc,
            GioiHanSuDung = 500,
            HoatDong = true
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã tạo mã khuyến mãi {maCode.Trim().ToUpper()}.";
        return RedirectToAction(nameof(Promotions));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleReviewVisibility(int id)
    {
        var rv = await _db.DanhGias.FindAsync(id);
        if (rv != null)
        {
            rv.HienThi = !rv.HienThi;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Promotions));
    }
}
