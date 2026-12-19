using Website_BánNộiThất.Areas.Admin.Data;
using Website_BánNộiThất.Areas.Admin.Helpers;
using Website_BánNộiThất.Areas.Admin.ViewModels.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Website_BánNộiThất.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "QuanTri")]
public class ReportsController : Controller
{
    private readonly QuanLyNoiThatContext _context;

    public ReportsController(QuanLyNoiThatContext context)
    {
        _context = context;
    }

    // GET: /Reports
    public async Task<IActionResult> Index(
        DateTime? fromDate,
        DateTime? toDate,
        string? groupBy = "day")
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
        {
            TempData["Error"] = "Ngày bắt đầu không được lớn hơn ngày kết thúc.";
            (fromDate, toDate) = (toDate, fromDate);
        }

        string normalizedGroupBy = groupBy?.Trim().ToLowerInvariant() switch
        {
            "week" => "week",
            "month" => "month",
            "year" => "year",
            _ => "day"
        };

        DateTime? start = fromDate?.Date;
        DateTime? endExclusive = toDate?.Date.AddDays(1);

        var model = new BusinessReportViewModel
        {
            FromDate = start,
            ToDate = toDate?.Date,
            GroupBy = normalizedGroupBy,
            TongSanPham = await _context.SanPhams.CountAsync(),
            SanPhamDangBan = await _context.SanPhams.CountAsync(x => x.TrangThai == 1),
            TongKhachHang = await _context.KhachHangs.CountAsync(),
            TongDonHang = await _context.DonHangs.CountAsync(),
            DonHangHoanThanh = await _context.DonHangs.CountAsync(x => x.TrangThaiDon == 5),
            TongDoanhThu = await _context.DonHangs
                .Where(x => x.TrangThaiDon == 5)
                .SumAsync(x => (decimal?)x.TongTien) ?? 0m
        };

        // Thống kê số đơn hàng theo trạng thái
        var statusStats = await _context.DonHangs
            .AsNoTracking()
            .GroupBy(x => x.TrangThaiDon)
            .Select(g => new
            {
                TrangThai = g.Key,
                SoLuong = g.Count(),
                TongGiaTri = g.Sum(o => (decimal?)o.TongTien) ?? 0m
            })
            .ToListAsync();

        var statusLookup = statusStats.ToDictionary(x => x.TrangThai);
        foreach (byte statusCode in Enumerable.Range(0, 8).Select(i => (byte)i))
        {
            statusLookup.TryGetValue(statusCode, out var stat);
            model.DonHangTheoTrangThai.Add(new OrderStatusBreakdownItem
            {
                TrangThai = statusCode,
                TenTrangThai = OrderStatusHelper.GetOrderStatusText(statusCode),
                BadgeClass = OrderStatusHelper.GetOrderStatusBadgeClass(statusCode),
                SoLuongDon = stat?.SoLuong ?? 0,
                TongGiaTri = stat?.TongGiaTri ?? 0m
            });
        }

        // B. Báo cáo doanh thu (đơn hoàn thành TrangThaiDon == 5)
        var completedOrdersQuery = _context.DonHangs
            .AsNoTracking()
            .Where(x => x.TrangThaiDon == 5);

        if (start.HasValue)
            completedOrdersQuery = completedOrdersQuery.Where(x => x.NgayTao >= start.Value);
        if (endExclusive.HasValue)
            completedOrdersQuery = completedOrdersQuery.Where(x => x.NgayTao < endExclusive.Value);

        var completedOrders = await completedOrdersQuery
            .Select(x => new
            {
                x.NgayTao,
                x.TamTinh,
                x.TienGiam,
                x.PhiVanChuyen,
                x.TongTien
            })
            .ToListAsync();

        model.SoDonHoanThanhTrongKy = completedOrders.Count;
        model.TongTamTinhTrongKy = completedOrders.Sum(x => x.TamTinh);
        model.TongGiamGiaTrongKy = completedOrders.Sum(x => x.TienGiam);
        model.TongPhiVanChuyenTrongKy = completedOrders.Sum(x => x.PhiVanChuyen);
        model.TongDoanhThuTrongKy = completedOrders.Sum(x => x.TongTien);

        model.DoanhThuTheoKy = normalizedGroupBy switch
        {
            "year" => completedOrders
                .GroupBy(x => x.NgayTao.Year)
                .OrderBy(g => g.Key)
                .Select(g => new RevenuePeriodItem
                {
                    NhanThoiGian = $"Năm {g.Key}",
                    NhanNgan = g.Key.ToString(),
                    SoDonHoanThanh = g.Count(),
                    TamTinh = g.Sum(x => x.TamTinh),
                    TongGiamGia = g.Sum(x => x.TienGiam),
                    PhiVanChuyen = g.Sum(x => x.PhiVanChuyen),
                    DoanhThu = g.Sum(x => x.TongTien)
                })
                .ToList(),
            "week" => completedOrders
                .GroupBy(x =>
                {
                    var d = x.NgayTao.Date;
                    return d.AddDays(-(((int)d.DayOfWeek + 6) % 7));
                })
                .OrderBy(g => g.Key)
                .Select(g => new RevenuePeriodItem
                {
                    NhanThoiGian = $"{g.Key:dd/MM/yyyy} – {g.Key.AddDays(6):dd/MM/yyyy}",
                    NhanNgan = $"{g.Key:dd/MM}",
                    SoDonHoanThanh = g.Count(),
                    TamTinh = g.Sum(x => x.TamTinh),
                    TongGiamGia = g.Sum(x => x.TienGiam),
                    PhiVanChuyen = g.Sum(x => x.PhiVanChuyen),
                    DoanhThu = g.Sum(x => x.TongTien)
                })
                .ToList(),
            "month" => completedOrders
                .GroupBy(x => new { x.NgayTao.Year, x.NgayTao.Month })
                .OrderBy(g => g.Key.Year)
                .ThenBy(g => g.Key.Month)
                .Select(g => new RevenuePeriodItem
                {
                    NhanThoiGian = $"Tháng {g.Key.Month:00}/{g.Key.Year}",
                    NhanNgan = $"{g.Key.Month:00}/{g.Key.Year}",
                    SoDonHoanThanh = g.Count(),
                    TamTinh = g.Sum(x => x.TamTinh),
                    TongGiamGia = g.Sum(x => x.TienGiam),
                    PhiVanChuyen = g.Sum(x => x.PhiVanChuyen),
                    DoanhThu = g.Sum(x => x.TongTien)
                })
                .ToList(),
            _ => completedOrders
                .GroupBy(x => x.NgayTao.Date)
                .OrderBy(g => g.Key)
                .Select(g => new RevenuePeriodItem
                {
                    NhanThoiGian = g.Key.ToString("dd/MM/yyyy"),
                    NhanNgan = g.Key.ToString("dd/MM"),
                    SoDonHoanThanh = g.Count(),
                    TamTinh = g.Sum(x => x.TamTinh),
                    TongGiamGia = g.Sum(x => x.TienGiam),
                    PhiVanChuyen = g.Sum(x => x.PhiVanChuyen),
                    DoanhThu = g.Sum(x => x.TongTien)
                })
                .ToList()
        };

        // C. Báo cáo sản phẩm
        var orderDetailsQuery = _context.ChiTietDonHangs
            .AsNoTracking()
            .Where(x => x.MaDonHangNavigation.TrangThaiDon == 5);

        if (start.HasValue)
            orderDetailsQuery = orderDetailsQuery.Where(x => x.MaDonHangNavigation.NgayTao >= start.Value);
        if (endExclusive.HasValue)
            orderDetailsQuery = orderDetailsQuery.Where(x => x.MaDonHangNavigation.NgayTao < endExclusive.Value);

        var salesByProduct = await orderDetailsQuery
            .GroupBy(x => x.MaSanPham)
            .Select(g => new
            {
                MaSanPham = g.Key,
                SoDonHang = g.Select(c => c.MaDonHang).Distinct().Count(),
                TongSoLuongBan = g.Sum(c => c.SoLuong),
                TongDoanhThu = g.Sum(c => (decimal?)(c.ThanhTien ?? (c.DonGia * c.SoLuong))) ?? 0m
            })
            .ToListAsync();

        var salesLookup = salesByProduct.ToDictionary(x => x.MaSanPham);

        var allProducts = await _context.SanPhams
            .AsNoTracking()
            .Include(x => x.MaDanhMucNavigation)
            .Select(x => new
            {
                x.MaSanPham,
                x.MaSku,
                x.TenSanPham,
                x.MaDanhMuc,
                TenDanhMuc = x.MaDanhMucNavigation.TenDanhMuc,
                GiaBanHienTai = x.GiaBanCuoi ?? x.GiaBan,
                x.TrangThai
            })
            .ToListAsync();

        var productSalesItems = allProducts
            .Select(p =>
            {
                salesLookup.TryGetValue(p.MaSanPham, out var s);
                return new ProductSalesReportItem
                {
                    MaSanPham = p.MaSanPham,
                    MaSku = p.MaSku,
                    TenSanPham = p.TenSanPham,
                    TenDanhMuc = p.TenDanhMuc,
                    GiaBanHienTai = p.GiaBanHienTai,
                    SoDonHang = s?.SoDonHang ?? 0,
                    TongSoLuongBan = s?.TongSoLuongBan ?? 0,
                    TongDoanhThu = s?.TongDoanhThu ?? 0m
                };
            })
            .ToList();

        model.SanPhamBanChay = productSalesItems
            .Where(x => x.TongSoLuongBan > 0)
            .OrderByDescending(x => x.TongSoLuongBan)
            .ThenByDescending(x => x.TongDoanhThu)
            .Take(10)
            .ToList();

        var activeProductIds = allProducts
            .Where(x => x.TrangThai == 1)
            .Select(x => x.MaSanPham)
            .ToHashSet();

        model.SanPhamBanCham = productSalesItems
            .Where(x => activeProductIds.Contains(x.MaSanPham))
            .OrderBy(x => x.TongSoLuongBan)
            .ThenBy(x => x.TongDoanhThu)
            .ThenBy(x => x.MaSanPham)
            .Take(10)
            .ToList();

        var categories = await _context.DanhMucs
            .AsNoTracking()
            .OrderBy(x => x.ThuTuHienThi)
            .ThenBy(x => x.TenDanhMuc)
            .Select(x => new { x.MaDanhMuc, x.TenDanhMuc })
            .ToListAsync();

        model.ThongKeTheoDanhMuc = categories
            .Select(c =>
            {
                var catProducts = allProducts.Where(p => p.MaDanhMuc == c.MaDanhMuc).ToList();
                var catSold = catProducts.Sum(p => salesLookup.TryGetValue(p.MaSanPham, out var s) ? s.TongSoLuongBan : 0);
                var catRevenue = catProducts.Sum(p => salesLookup.TryGetValue(p.MaSanPham, out var s) ? s.TongDoanhThu : 0m);

                return new CategoryProductStatsItem
                {
                    MaDanhMuc = c.MaDanhMuc,
                    TenDanhMuc = c.TenDanhMuc,
                    TongSoSanPham = catProducts.Count,
                    SoSanPhamDangBan = catProducts.Count(p => p.TrangThai == 1),
                    SoSanPhamNgungOrAn = catProducts.Count(p => p.TrangThai != 1),
                    TongSoLuongBan = catSold,
                    TongDoanhThu = catRevenue
                };
            })
            .ToList();

        return View(model);
    }

    // GET: /Reports/Inventory
    public async Task<IActionResult> Inventory(
        int? maKho,
        DateTime? fromDate,
        DateTime? toDate,
        string? search)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
        {
            TempData["Error"] = "Ngày bắt đầu không được lớn hơn ngày kết thúc.";
            (fromDate, toDate) = (toDate, fromDate);
        }

        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        DateTime? start = fromDate?.Date;
        DateTime? endExclusive = toDate?.Date.AddDays(1);

        var warehouses = await _context.Khos
            .AsNoTracking()
            .OrderBy(x => x.TenKho)
            .ToListAsync();

        if (maKho.HasValue && !warehouses.Any(x => x.MaKho == maKho.Value))
            maKho = null;

        var model = new InventoryReportViewModel
        {
            MaKho = maKho,
            FromDate = start,
            ToDate = toDate?.Date,
            Search = search,
            DanhSachKho = warehouses.Select(k => new SelectListItem
            {
                Value = k.MaKho.ToString(),
                Text = k.HoatDong ? k.TenKho : $"{k.TenKho} (Ngừng hoạt động)",
                Selected = maKho.HasValue && k.MaKho == maKho.Value
            }).ToList()
        };

        var tonKhoQuery = _context.TonKhos
            .AsNoTracking()
            .Include(x => x.MaKhoNavigation)
            .Include(x => x.MaSanPhamNavigation)
                .ThenInclude(p => p.MaDanhMucNavigation)
            .AsQueryable();

        if (maKho.HasValue)
            tonKhoQuery = tonKhoQuery.Where(x => x.MaKho == maKho.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            tonKhoQuery = tonKhoQuery.Where(x =>
                x.MaSanPhamNavigation.TenSanPham.Contains(search) ||
                x.MaSanPhamNavigation.MaSku.Contains(search) ||
                x.MaKhoNavigation.TenKho.Contains(search));
        }

        var tonKhoRows = await tonKhoQuery
            .Select(x => new
            {
                x.MaKho,
                TenKho = x.MaKhoNavigation.TenKho,
                x.MaSanPham,
                MaSku = x.MaSanPhamNavigation.MaSku,
                TenSanPham = x.MaSanPhamNavigation.TenSanPham,
                MaDanhMuc = x.MaSanPhamNavigation.MaDanhMuc,
                TenDanhMuc = x.MaSanPhamNavigation.MaDanhMucNavigation.TenDanhMuc,
                x.SoLuongTon,
                x.SoLuongGiuCho,
                SoLuongKhaDung = x.SoLuongKhaDung ?? (x.SoLuongTon - x.SoLuongGiuCho),
                x.MucTonToiThieu,
                x.NgayCapNhat
            })
            .ToListAsync();

        model.TongSoDongTonKho = tonKhoRows.Count;
        model.TongSoLuongTon = tonKhoRows.Sum(x => x.SoLuongTon);
        model.TongSoLuongGiuCho = tonKhoRows.Sum(x => x.SoLuongGiuCho);
        model.TongSoLuongKhaDung = tonKhoRows.Sum(x => x.SoLuongKhaDung);
        model.SoMatHangSapHet = tonKhoRows.Count(x => x.SoLuongKhaDung <= x.MucTonToiThieu && x.SoLuongTon > 0);
        model.SoMatHangHetHang = tonKhoRows.Count(x => x.SoLuongTon <= 0 || x.SoLuongKhaDung <= 0);

        model.TonKhoTheoDanhMuc = tonKhoRows
            .GroupBy(x => new { x.MaDanhMuc, x.TenDanhMuc })
            .OrderByDescending(g => g.Sum(i => i.SoLuongTon))
            .ThenBy(g => g.Key.TenDanhMuc)
            .Select(g => new InventoryCategoryStatsItem
            {
                MaDanhMuc = g.Key.MaDanhMuc,
                TenDanhMuc = g.Key.TenDanhMuc,
                SoSanPham = g.Select(i => i.MaSanPham).Distinct().Count(),
                TongTon = g.Sum(i => i.SoLuongTon),
                TongGiuCho = g.Sum(i => i.SoLuongGiuCho),
                TongKhaDung = g.Sum(i => i.SoLuongKhaDung),
                SoMatHangSapHet = g.Count(i => i.SoLuongKhaDung <= i.MucTonToiThieu)
            })
            .ToList();

        model.SanPhamSapHet = tonKhoRows
            .Where(x => x.SoLuongKhaDung <= x.MucTonToiThieu || x.SoLuongTon <= 0)
            .OrderBy(x => x.SoLuongKhaDung)
            .ThenBy(x => x.SoLuongTon)
            .ThenBy(x => x.TenSanPham)
            .Select(x => new InventoryLowStockItem
            {
                MaKho = x.MaKho,
                TenKho = x.TenKho,
                MaSanPham = x.MaSanPham,
                MaSku = x.MaSku,
                TenSanPham = x.TenSanPham,
                SoLuongTon = x.SoLuongTon,
                SoLuongGiuCho = x.SoLuongGiuCho,
                SoLuongKhaDung = x.SoLuongKhaDung,
                MucTonToiThieu = x.MucTonToiThieu
            })
            .ToList();

        model.TonKhoTheoSanPham = tonKhoRows
            .OrderBy(x => x.SoLuongKhaDung)
            .ThenBy(x => x.TenSanPham)
            .Select(x => new InventoryProductItem
            {
                MaKho = x.MaKho,
                TenKho = x.TenKho,
                MaSanPham = x.MaSanPham,
                MaSku = x.MaSku,
                TenSanPham = x.TenSanPham,
                TenDanhMuc = x.TenDanhMuc,
                SoLuongTon = x.SoLuongTon,
                SoLuongGiuCho = x.SoLuongGiuCho,
                SoLuongKhaDung = x.SoLuongKhaDung,
                MucTonToiThieu = x.MucTonToiThieu,
                NgayCapNhat = x.NgayCapNhat
            })
            .ToList();

        // Phiếu nhập kho
        var importReceiptsQuery = _context.PhieuNhapKhos
            .AsNoTracking()
            .AsQueryable();

        if (maKho.HasValue)
            importReceiptsQuery = importReceiptsQuery.Where(x => x.MaKho == maKho.Value);
        if (start.HasValue)
            importReceiptsQuery = importReceiptsQuery.Where(x => x.NgayTao >= start.Value);
        if (endExclusive.HasValue)
            importReceiptsQuery = importReceiptsQuery.Where(x => x.NgayTao < endExclusive.Value);

        model.TongPhieuNhap = await importReceiptsQuery.CountAsync();
        model.PhieuNhapHoanTat = await importReceiptsQuery.CountAsync(x => x.TrangThai == 1);
        model.TongGiaTriNhap = await importReceiptsQuery
            .Where(x => x.TrangThai == 1)
            .SumAsync(x => (decimal?)x.TongTien) ?? 0m;

        var importDetailsQuery = _context.ChiTietPhieuNhaps
            .AsNoTracking()
            .Where(x => x.MaPhieuNhapNavigation.TrangThai == 1);

        if (maKho.HasValue)
            importDetailsQuery = importDetailsQuery.Where(x => x.MaPhieuNhapNavigation.MaKho == maKho.Value);
        if (start.HasValue)
            importDetailsQuery = importDetailsQuery.Where(x => x.MaPhieuNhapNavigation.NgayTao >= start.Value);
        if (endExclusive.HasValue)
            importDetailsQuery = importDetailsQuery.Where(x => x.MaPhieuNhapNavigation.NgayTao < endExclusive.Value);

        model.TongSoLuongNhap = await importDetailsQuery.SumAsync(x => (int?)x.SoLuong) ?? 0;

        // Phiếu xuất kho
        var exportReceiptsQuery = _context.PhieuXuatKhos
            .AsNoTracking()
            .AsQueryable();

        if (maKho.HasValue)
            exportReceiptsQuery = exportReceiptsQuery.Where(x => x.MaKho == maKho.Value);
        if (start.HasValue)
            exportReceiptsQuery = exportReceiptsQuery.Where(x => x.NgayTao >= start.Value);
        if (endExclusive.HasValue)
            exportReceiptsQuery = exportReceiptsQuery.Where(x => x.NgayTao < endExclusive.Value);

        model.TongPhieuXuat = await exportReceiptsQuery.CountAsync();
        model.PhieuXuatHoanTat = await exportReceiptsQuery.CountAsync(x => x.TrangThai == 1);

        var exportDetailsQuery = _context.ChiTietPhieuXuats
            .AsNoTracking()
            .Where(x => x.MaPhieuXuatNavigation.TrangThai == 1);

        if (maKho.HasValue)
            exportDetailsQuery = exportDetailsQuery.Where(x => x.MaPhieuXuatNavigation.MaKho == maKho.Value);
        if (start.HasValue)
            exportDetailsQuery = exportDetailsQuery.Where(x => x.MaPhieuXuatNavigation.NgayTao >= start.Value);
        if (endExclusive.HasValue)
            exportDetailsQuery = exportDetailsQuery.Where(x => x.MaPhieuXuatNavigation.NgayTao < endExclusive.Value);

        model.TongSoLuongXuat = await exportDetailsQuery.SumAsync(x => (int?)x.SoLuong) ?? 0;

        // Lịch sử tồn kho (nhập, xuất, điều chỉnh, hoàn trả)
        var historyQuery = _context.LichSuTonKhos
            .AsNoTracking()
            .Include(x => x.MaKhoNavigation)
            .Include(x => x.MaSanPhamNavigation)
            .Include(x => x.NguoiTaoNavigation)
            .AsQueryable();

        if (maKho.HasValue)
            historyQuery = historyQuery.Where(x => x.MaKho == maKho.Value);
        if (start.HasValue)
            historyQuery = historyQuery.Where(x => x.NgayTao >= start.Value);
        if (endExclusive.HasValue)
            historyQuery = historyQuery.Where(x => x.NgayTao < endExclusive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            historyQuery = historyQuery.Where(x =>
                x.MaSanPhamNavigation.TenSanPham.Contains(search) ||
                x.MaSanPhamNavigation.MaSku.Contains(search) ||
                x.MaKhoNavigation.TenKho.Contains(search));
        }

        var historySummaryRaw = await historyQuery
            .GroupBy(x => x.LoaiGiaoDich)
            .Select(g => new
            {
                LoaiGiaoDich = g.Key,
                SoLuot = g.Count(),
                TongThayDoi = g.Sum(i => i.SoLuongThayDoi)
            })
            .ToListAsync();

        model.TongHopTheoLoaiGiaoDich = historySummaryRaw
            .Select(x => new InventoryMovementTypeSummary
            {
                LoaiGiaoDich = x.LoaiGiaoDich,
                TenLoaiGiaoDich = GetInventoryTransactionLabel(x.LoaiGiaoDich),
                SoLuotGiaoDich = x.SoLuot,
                TongThayDoi = x.TongThayDoi
            })
            .OrderBy(x => x.LoaiGiaoDich)
            .ToList();

        var movementRaw = await historyQuery
            .Where(x => x.LoaiGiaoDich == "RECEIPT" || x.LoaiGiaoDich == "ISSUE")
            .Select(x => new
            {
                x.NgayTao,
                x.LoaiGiaoDich,
                x.SoLuongThayDoi
            })
            .ToListAsync();

        model.BienDongNhapXuatTheoNgay = movementRaw
            .GroupBy(x => x.NgayTao.Date)
            .OrderBy(g => g.Key)
            .Select(g => new InventoryMovementPeriodItem
            {
                Ngay = g.Key,
                SoLuongNhap = g.Where(i => i.LoaiGiaoDich == "RECEIPT").Sum(i => Math.Abs(i.SoLuongThayDoi)),
                SoLuongXuat = g.Where(i => i.LoaiGiaoDich == "ISSUE").Sum(i => Math.Abs(i.SoLuongThayDoi))
            })
            .ToList();

        model.LichSuNhapXuat = await historyQuery
            .OrderByDescending(x => x.NgayTao)
            .ThenByDescending(x => x.MaGiaoDichKho)
            .Take(50)
            .Select(x => new InventoryHistoryItem
            {
                MaGiaoDichKho = x.MaGiaoDichKho,
                TenKho = x.MaKhoNavigation.TenKho,
                MaSanPham = x.MaSanPham,
                MaSku = x.MaSanPhamNavigation.MaSku,
                TenSanPham = x.MaSanPhamNavigation.TenSanPham,
                LoaiGiaoDich = x.LoaiGiaoDich,
                TenLoaiGiaoDich = GetInventoryTransactionLabel(x.LoaiGiaoDich),
                SoLuongThayDoi = x.SoLuongThayDoi,
                LoaiThamChieu = x.LoaiThamChieu,
                MaThamChieu = x.MaThamChieu,
                NguoiThucHien = x.NguoiTaoNavigation != null ? x.NguoiTaoNavigation.HoTen : null,
                GhiChu = x.GhiChu,
                NgayTao = x.NgayTao
            })
            .ToListAsync();

        return View(model);
    }

    private static string GetInventoryTransactionLabel(string type) => type switch
    {
        "RECEIPT" => "Nhập kho",
        "ISSUE" => "Xuất kho",
        "ADJUST" => "Điều chỉnh",
        "RETURN" => "Hoàn trả",
        _ => type
    };
}
