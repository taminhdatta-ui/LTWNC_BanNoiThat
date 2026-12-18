using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Website_BánNộiThất.Models.Api.Kho;
using Website_BánNộiThất.Models.Entities;
using Website_BánNộiThất.Services;
using Website_BánNộiThất.Models.ViewModels;

namespace Website_BánNộiThất.Services;

public class ApiUnauthorizedException : Exception
{
    public ApiUnauthorizedException() : base("Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.") { }
}

public class KhoApiClient
{
    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public KhoApiClient(HttpClient http, IHttpContextAccessor httpContextAccessor)
    {
        _http = http;
        _httpContextAccessor = httpContextAccessor;
    }

    private Uri ResolveUri(string relativePath)
    {
        var req = _httpContextAccessor.HttpContext?.Request;
        if (req != null && req.Host.HasValue)
        {
            var baseUri = new Uri($"{req.Scheme}://{req.Host}/");
            return new Uri(baseUri, relativePath.TrimStart('/'));
        }
        if (_http.BaseAddress != null)
            return new Uri(_http.BaseAddress, relativePath.TrimStart('/'));
        return new Uri(relativePath, UriKind.RelativeOrAbsolute);
    }

    private void AttachBearer()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var token = user != null ? AuthService.GetAccessToken(user) : null;
        if (string.IsNullOrEmpty(token))
            throw new ApiUnauthorizedException();

        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private async Task<T> GetAsync<T>(string url)
    {
        AttachBearer();
        var resp = await _http.GetAsync(ResolveUri(url));
        if (resp.StatusCode == HttpStatusCode.Unauthorized)
            throw new ApiUnauthorizedException();
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<T>(JsonOpts))!;
    }

    private async Task<(bool Ok, string Message, int? CreatedId)> SendForResultAsync(HttpMethod method, string url, object? body = null)
    {
        AttachBearer();
        using var req = new HttpRequestMessage(method, ResolveUri(url));
        if (body != null)
            req.Content = JsonContent.Create(body);

        var resp = await _http.SendAsync(req);
        if (resp.StatusCode == HttpStatusCode.Unauthorized)
            throw new ApiUnauthorizedException();

        var parsed = await TryReadResultAsync(resp);
        if (resp.IsSuccessStatusCode)
            return (parsed?.Ok ?? true, parsed?.Message ?? "Thao tác thành công.", parsed?.CreatedId);

        return (false, parsed?.Message ?? $"Lỗi từ API ({(int)resp.StatusCode}).", parsed?.CreatedId);
    }

    private static async Task<ApiResultDto?> TryReadResultAsync(HttpResponseMessage resp)
    {
        try
        {
            return await resp.Content.ReadFromJsonAsync<ApiResultDto>(JsonOpts);
        }
        catch
        {
            return null;
        }
    }

    // ---------- Auth & Profile ----------
    public async Task<(bool Ok, string? Error, LoginResponseDto? Data)> LoginAsync(string email, string password)
    {
        var resp = await _http.PostAsJsonAsync(ResolveUri("api/warehouse/auth/login"), new LoginRequestDto
        {
            Email = email,
            Password = password
        });

        if (resp.IsSuccessStatusCode)
        {
            var data = await resp.Content.ReadFromJsonAsync<LoginResponseDto>(JsonOpts);
            return (true, null, data);
        }

        var err = await TryReadResultAsync(resp);
        return (false, err?.Message ?? "Email hoặc mật khẩu không đúng.", null);
    }

    public async Task<WarehouseProfileVm> GetProfileAsync()
    {
        var p = await GetAsync<StaffProfileDto>("api/warehouse/auth/profile");
        return new WarehouseProfileVm
        {
            MaNguoiDung = p.MaNguoiDung,
            HoTen = p.HoTen,
            Email = p.Email,
            SoDienThoai = p.SoDienThoai,
            MaNhanVien = p.MaNhanVien,
            ChucVu = p.ChucVu,
            TenKho = p.TenKho,
            DiaChiKho = p.DiaChiKho,
            NgayVaoLam = p.NgayVaoLam,
            TenVaiTro = p.TenVaiTro
        };
    }

    public async Task<(bool Ok, string Message, UpdateProfileResponseDto? Data)> UpdateProfileAsync(WarehouseProfileVm model)
    {
        AttachBearer();
        var resp = await _http.PutAsJsonAsync(ResolveUri("api/warehouse/auth/profile"), new
        {
            model.HoTen,
            model.Email,
            model.SoDienThoai
        });

        if (resp.StatusCode == HttpStatusCode.Unauthorized)
            throw new ApiUnauthorizedException();

        if (resp.IsSuccessStatusCode)
        {
            var data = await resp.Content.ReadFromJsonAsync<UpdateProfileResponseDto>(JsonOpts);
            return (true, data?.Message ?? "Cập nhật hồ sơ thành công.", data);
        }

        var err = await TryReadResultAsync(resp);
        return (false, err?.Message ?? "Không thể cập nhật hồ sơ.", null);
    }

    public Task<(bool Ok, string Message, int? CreatedId)> ChangePasswordAsync(string currentPassword, string newPassword, string confirmNewPassword) =>
        SendForResultAsync(HttpMethod.Post, "api/warehouse/auth/change-password", new
        {
            currentPassword,
            newPassword,
            confirmNewPassword
        });

    // ---------- Badges & Dashboard ----------
    public Task<SidebarBadgesDto> GetBadgesAsync() =>
        GetAsync<SidebarBadgesDto>("api/warehouse/badges");

    public async Task<WarehouseDashboardVm> GetDashboardAsync()
    {
        var dto = await GetAsync<DashboardResponseDto>("api/warehouse/dashboard");
        return new WarehouseDashboardVm
        {
            DisplayName = dto.DisplayName,
            WarehouseName = dto.WarehouseName,
            TotalSkuCount = dto.TotalSkuCount,
            TotalUnitCount = dto.TotalUnitCount,
            PendingOrderCount = dto.PendingOrderCount,
            LowStockCount = dto.LowStockCount,
            DefectPendingCount = dto.DefectPendingCount,
            RecentOrders = dto.RecentOrders.Select(ToDonHang).ToList(),
            LowStockItems = dto.LowStockItems.Select(ToTonKho).ToList(),
            RecentHistories = dto.RecentHistories.Select(ToLichSuTonKho).ToList()
        };
    }

    // ---------- Orders ----------
    public async Task<WarehouseOrdersVm> GetOrdersAsync(string status, string? search)
    {
        var url = $"api/warehouse/orders?status={Uri.EscapeDataString(status ?? "pending")}";
        if (!string.IsNullOrWhiteSpace(search))
            url += $"&search={Uri.EscapeDataString(search.Trim())}";

        var dto = await GetAsync<OrdersListResponseDto>(url);
        return new WarehouseOrdersVm
        {
            Orders = dto.Orders.Select(ToDonHang).ToList(),
            Search = search,
            StatusFilter = status ?? "pending",
            CountAllRelevant = dto.CountAllRelevant,
            CountConfirmed = dto.CountConfirmed,
            CountPreparing = dto.CountPreparing,
            CountReadyToShip = dto.CountReadyToShip
        };
    }

    public async Task<WarehouseOrderDetailVm?> GetOrderDetailAsync(int id)
    {
        AttachBearer();
        var resp = await _http.GetAsync(ResolveUri($"api/warehouse/orders/{id}"));
        if (resp.StatusCode == HttpStatusCode.Unauthorized)
            throw new ApiUnauthorizedException();
        if (resp.StatusCode == HttpStatusCode.NotFound)
            return null;
        resp.EnsureSuccessStatusCode();

        var dto = (await resp.Content.ReadFromJsonAsync<OrderDetailResponseDto>(JsonOpts))!;
        var order = ToDonHang(dto.Order);
        order.LichSuTrangThais = dto.StatusHistories.Select(h => new LichSuTrangThaiDonHang
        {
            TrangThaiMoi = h.TrangThaiMoi,
            GhiChu = h.GhiChu,
            NgayThayDoi = h.NgayThayDoi,
            NguoiThayDoiNavigation = new NguoiDung { HoTen = h.NguoiThayDoiTen ?? "Hệ thống" }
        }).ToList();

        return new WarehouseOrderDetailVm
        {
            Order = order,
            WarehouseName = dto.WarehouseName,
            AvailableByProduct = dto.AvailableByProduct
        };
    }

    public Task<(bool Ok, string Message, int? CreatedId)> StartPreparingAsync(int maDonHang, string? ghiChu) =>
        SendForResultAsync(HttpMethod.Post, $"api/warehouse/orders/{maDonHang}/start-preparing", new { ghiChu });

    public Task<(bool Ok, string Message, int? CreatedId)> ExportOrderAsync(int maDonHang, string? ghiChu) =>
        SendForResultAsync(HttpMethod.Post, $"api/warehouse/orders/{maDonHang}/export", new { ghiChu });

    // ---------- Inventory & Stocktake ----------
    public async Task<WarehouseInventoryVm> GetInventoryAsync(string? search, int? categoryId, string? stockFilter)
    {
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search.Trim())}");
        if (categoryId.HasValue) qs.Add($"categoryId={categoryId.Value}");
        if (!string.IsNullOrWhiteSpace(stockFilter)) qs.Add($"stockFilter={Uri.EscapeDataString(stockFilter)}");
        var url = "api/warehouse/inventory" + (qs.Count > 0 ? "?" + string.Join("&", qs) : "");

        var dto = await GetAsync<InventoryListResponseDto>(url);
        return new WarehouseInventoryVm
        {
            Items = dto.Items.Select(ToTonKho).ToList(),
            Categories = dto.Categories.Select(c => new DanhMuc { MaDanhMuc = c.MaDanhMuc, TenDanhMuc = c.TenDanhMuc }).ToList(),
            Search = search,
            CategoryId = categoryId,
            StockFilter = stockFilter,
            TotalSku = dto.TotalSku,
            TotalUnits = dto.TotalUnits,
            LowStockCount = dto.LowStockCount,
            OutOfStockCount = dto.OutOfStockCount
        };
    }

    public async Task<WarehouseStocktakeVm> GetStocktakeAsync(string? search, int? categoryId)
    {
        var qs = new List<string> { "onlyMyWarehouse=true" };
        if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search.Trim())}");
        if (categoryId.HasValue) qs.Add($"categoryId={categoryId.Value}");
        var url = "api/warehouse/inventory?" + string.Join("&", qs);

        var dto = await GetAsync<InventoryListResponseDto>(url);
        return new WarehouseStocktakeVm
        {
            Items = dto.Items.Select(ToTonKho).ToList(),
            Categories = dto.Categories.Select(c => new DanhMuc { MaDanhMuc = c.MaDanhMuc, TenDanhMuc = c.TenDanhMuc }).ToList(),
            WarehouseName = dto.WarehouseName,
            Search = search,
            CategoryId = categoryId
        };
    }

    public Task<(bool Ok, string Message, int? CreatedId)> AdjustStockAsync(int maKho, int maSanPham, int newQuantity, string? ghiChu) =>
        SendForResultAsync(HttpMethod.Post, "api/warehouse/inventory/adjust", new
        {
            maKho,
            maSanPham,
            newQuantity,
            ghiChu
        });

    // ---------- Imports ----------
    public async Task<WarehouseImportsVm> GetImportsAsync(string? status, int? productId)
    {
        var url = "api/warehouse/imports" + (!string.IsNullOrWhiteSpace(status) ? $"?status={Uri.EscapeDataString(status)}" : "");
        var dto = await GetAsync<ImportsListResponseDto>(url);
        return new WarehouseImportsVm
        {
            Receipts = dto.Receipts.Select(ToPhieuNhap).ToList(),
            Suppliers = dto.Suppliers.Select(s => new NhaCungCap { MaNhaCungCap = s.MaNhaCungCap, TenNhaCungCap = s.TenNhaCungCap }).ToList(),
            Products = dto.Products.Select(p => new SanPham { MaSanPham = p.MaSanPham, MaSKU = p.MaSKU, TenSanPham = p.TenSanPham, GiaNhap = p.GiaNhap }).ToList(),
            StatusFilter = status,
            PreselectedProductId = productId,
            DraftCount = dto.DraftCount,
            CompletedCount = dto.CompletedCount
        };
    }

    public async Task<WarehouseImportDetailVm?> GetImportDetailAsync(int id)
    {
        AttachBearer();
        var resp = await _http.GetAsync(ResolveUri($"api/warehouse/imports/{id}"));
        if (resp.StatusCode == HttpStatusCode.Unauthorized)
            throw new ApiUnauthorizedException();
        if (resp.StatusCode == HttpStatusCode.NotFound)
            return null;
        resp.EnsureSuccessStatusCode();

        var dto = (await resp.Content.ReadFromJsonAsync<ImportDetailResponseDto>(JsonOpts))!;
        return new WarehouseImportDetailVm
        {
            Receipt = ToPhieuNhap(dto.Receipt),
            Products = dto.Products.Select(p => new SanPham { MaSanPham = p.MaSanPham, MaSKU = p.MaSKU, TenSanPham = p.TenSanPham, GiaNhap = p.GiaNhap }).ToList()
        };
    }

    public Task<(bool Ok, string Message, int? CreatedId)> CreateImportAsync(int maNhaCungCap, int maSanPham, int soLuong, decimal donGiaNhap, string? ghiChu, bool completeNow) =>
        SendForResultAsync(HttpMethod.Post, "api/warehouse/imports", new
        {
            maNhaCungCap,
            maSanPham,
            soLuong,
            donGiaNhap,
            ghiChu,
            completeNow
        });

    public Task<(bool Ok, string Message, int? CreatedId)> AddImportItemAsync(int maPhieuNhap, int maSanPham, int soLuong, decimal donGiaNhap) =>
        SendForResultAsync(HttpMethod.Post, $"api/warehouse/imports/{maPhieuNhap}/items", new
        {
            maSanPham,
            soLuong,
            donGiaNhap
        });

    public Task<(bool Ok, string Message, int? CreatedId)> RemoveImportItemAsync(int maPhieuNhap, int maChiTiet) =>
        SendForResultAsync(HttpMethod.Delete, $"api/warehouse/imports/{maPhieuNhap}/items/{maChiTiet}");

    public Task<(bool Ok, string Message, int? CreatedId)> CompleteImportAsync(int maPhieuNhap) =>
        SendForResultAsync(HttpMethod.Post, $"api/warehouse/imports/{maPhieuNhap}/complete");

    public Task<(bool Ok, string Message, int? CreatedId)> CancelImportAsync(int maPhieuNhap) =>
        SendForResultAsync(HttpMethod.Post, $"api/warehouse/imports/{maPhieuNhap}/cancel");

    // ---------- Exports ----------
    public async Task<WarehouseExportsVm> GetExportsAsync(string? status, string? search)
    {
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(status)) qs.Add($"status={Uri.EscapeDataString(status)}");
        if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search.Trim())}");
        var url = "api/warehouse/exports" + (qs.Count > 0 ? "?" + string.Join("&", qs) : "");

        var dto = await GetAsync<ExportsListResponseDto>(url);
        return new WarehouseExportsVm
        {
            Issues = dto.Issues.Select(ToPhieuXuat).ToList(),
            OrdersAwaitingExport = dto.OrdersAwaitingExport.Select(ToDonHang).ToList(),
            Search = search,
            StatusFilter = status
        };
    }

    public async Task<WarehouseExportDetailVm?> GetExportDetailAsync(int id)
    {
        AttachBearer();
        var resp = await _http.GetAsync(ResolveUri($"api/warehouse/exports/{id}"));
        if (resp.StatusCode == HttpStatusCode.Unauthorized)
            throw new ApiUnauthorizedException();
        if (resp.StatusCode == HttpStatusCode.NotFound)
            return null;
        resp.EnsureSuccessStatusCode();

        var dto = (await resp.Content.ReadFromJsonAsync<ExportSlipDto>(JsonOpts))!;
        return new WarehouseExportDetailVm { Issue = ToPhieuXuat(dto) };
    }

    // ---------- Defects ----------
    public async Task<WarehouseDefectsVm> GetDefectsAsync(string? status)
    {
        var url = "api/warehouse/defects" + (!string.IsNullOrWhiteSpace(status) ? $"?status={Uri.EscapeDataString(status)}" : "");
        var dto = await GetAsync<DefectsListResponseDto>(url);
        return new WarehouseDefectsVm
        {
            Defects = dto.Defects.Select(d => new WarehouseDefectRowVm
            {
                MaGiaoDichKho = d.MaGiaoDichKho,
                Code = d.Code,
                MaKho = d.MaKho,
                MaSanPham = d.MaSanPham,
                MaSKU = d.MaSKU,
                TenSanPham = d.TenSanPham,
                AnhChinh = d.AnhChinh,
                SoLuong = d.SoLuong,
                LyDo = d.LyDo,
                HuongXuLy = d.HuongXuLy,
                TrangThai = d.TrangThai,
                DaHoanTat = d.DaHoanTat,
                NguoiTaoTen = d.NguoiTaoTen,
                NgayTao = d.NgayTao
            }).ToList(),
            InventoryItems = dto.InventoryItems.Select(ToTonKho).ToList(),
            StatusFilter = status,
            PendingCount = dto.PendingCount,
            ResolvedCount = dto.ResolvedCount
        };
    }

    public Task<(bool Ok, string Message, int? CreatedId)> ReportDefectAsync(int maSanPham, int soLuong, string lyDo, string huongXuLy, string? ghiChu) =>
        SendForResultAsync(HttpMethod.Post, "api/warehouse/defects", new
        {
            maSanPham,
            soLuong,
            lyDo,
            huongXuLy,
            ghiChu
        });

    public Task<(bool Ok, string Message, int? CreatedId)> ResolveDefectAsync(long maGiaoDichKho, bool nhapLaiKho) =>
        SendForResultAsync(HttpMethod.Post, $"api/warehouse/defects/{maGiaoDichKho}/resolve", new { nhapLaiKho });

    // ---------- History ----------
    public async Task<WarehouseHistoryVm> GetHistoryAsync(string? search, string? type, DateTime? fromDate, DateTime? toDate)
    {
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(search)) qs.Add($"search={Uri.EscapeDataString(search.Trim())}");
        if (!string.IsNullOrWhiteSpace(type)) qs.Add($"type={Uri.EscapeDataString(type)}");
        if (fromDate.HasValue) qs.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
        if (toDate.HasValue) qs.Add($"toDate={toDate.Value:yyyy-MM-dd}");
        var url = "api/warehouse/history" + (qs.Count > 0 ? "?" + string.Join("&", qs) : "");

        var dto = await GetAsync<HistoryListResponseDto>(url);
        return new WarehouseHistoryVm
        {
            Records = dto.Records.Select(ToLichSuTonKho).ToList(),
            Search = search,
            TypeFilter = type,
            FromDate = fromDate,
            ToDate = toDate,
            TotalReceiptUnits = dto.TotalReceiptUnits,
            TotalIssueUnits = dto.TotalIssueUnits,
            TotalAdjustCount = dto.TotalAdjustCount
        };
    }

    // ---------- Mapping Helpers ----------
    private static TonKho ToTonKho(InventoryItemDto i) => new()
    {
        MaKho = i.MaKho,
        MaSanPham = i.MaSanPham,
        SoLuongTon = i.SoLuongTon,
        SoLuongGiuCho = i.SoLuongGiuCho,
        SoLuongKhaDung = i.SoLuongKhaDung,
        MucTonToiThieu = i.MucTonToiThieu,
        NgayCapNhat = i.NgayCapNhat,
        Kho = new Kho { MaKho = i.MaKho, TenKho = i.TenKho },
        SanPham = new SanPham
        {
            MaSanPham = i.MaSanPham,
            MaDanhMuc = i.MaDanhMuc,
            MaSKU = i.MaSKU,
            TenSanPham = i.TenSanPham,
            ChatLieu = i.ChatLieu,
            MauSac = i.MauSac,
            GiaBanCuoi = i.GiaBanCuoi,
            DanhMuc = new DanhMuc { MaDanhMuc = i.MaDanhMuc, TenDanhMuc = i.TenDanhMuc },
            HinhAnhs = new List<HinhAnhSanPham> { new() { DuongDanAnh = i.AnhChinh, LaAnhChinh = true } }
        }
    };

    private static DonHang ToDonHang(OrderSummaryDto o) => new()
    {
        MaDonHang = o.MaDonHang,
        SoDonHang = o.SoDonHang,
        NgayTao = o.NgayTao,
        TenNguoiNhan = o.TenNguoiNhan,
        SdtNguoiNhan = o.SdtNguoiNhan,
        DiaChiGiaoHang = o.DiaChiGiaoHang,
        TongTien = o.TongTien,
        PhuongThucThanhToan = o.PhuongThucThanhToan,
        TrangThaiThanhToan = o.TrangThaiThanhToan,
        TrangThaiDon = o.TrangThaiDon,
        GhiChu = o.GhiChu,
        PhieuXuatKho = o.MaPhieuXuat.HasValue
            ? new PhieuXuatKho
            {
                MaPhieuXuat = o.MaPhieuXuat.Value,
                SoPhieuXuat = o.SoPhieuXuat ?? "",
                TrangThai = o.TrangThaiPhieuXuat ?? 0
            }
            : null,
        ChiTiets = o.ChiTiets.Select(c => new ChiTietDonHang
        {
            MaSanPham = c.MaSanPham,
            TenSanPham = c.TenSanPham,
            SoLuong = c.SoLuong,
            DonGia = c.DonGia,
            ThanhTien = c.ThanhTien,
            SanPham = new SanPham
            {
                MaSanPham = c.MaSanPham,
                MaSKU = c.MaSKU,
                TenSanPham = c.TenSanPham,
                HinhAnhs = new List<HinhAnhSanPham> { new() { DuongDanAnh = c.AnhChinh, LaAnhChinh = true } }
            }
        }).ToList()
    };

    private static PhieuNhapKho ToPhieuNhap(ImportReceiptDto r) => new()
    {
        MaPhieuNhap = r.MaPhieuNhap,
        SoPhieuNhap = r.SoPhieuNhap,
        TrangThai = r.TrangThai,
        TongTien = r.TongTien,
        GhiChu = r.GhiChu,
        NgayTao = r.NgayTao,
        NgayHoanTat = r.NgayHoanTat,
        NhaCungCap = new NhaCungCap { TenNhaCungCap = r.TenNhaCungCap },
        Kho = new Kho { TenKho = r.TenKho },
        NguoiTaoNavigation = new NhanVienKho { NguoiDung = new NguoiDung { HoTen = r.NguoiTaoTen } },
        ChiTiets = r.ChiTiets.Select(c => new ChiTietPhieuNhap
        {
            MaChiTiet = c.MaChiTiet,
            MaSanPham = c.MaSanPham,
            SoLuong = c.SoLuong,
            DonGiaNhap = c.DonGiaNhap,
            ThanhTien = c.ThanhTien,
            SanPham = new SanPham
            {
                MaSanPham = c.MaSanPham,
                MaSKU = c.MaSKU,
                TenSanPham = c.TenSanPham
            }
        }).ToList()
    };

    private static PhieuXuatKho ToPhieuXuat(ExportSlipDto x) => new()
    {
        MaPhieuXuat = x.MaPhieuXuat,
        SoPhieuXuat = x.SoPhieuXuat,
        MaDonHang = x.MaDonHang,
        TrangThai = x.TrangThai,
        GhiChu = x.GhiChu,
        NgayTao = x.NgayTao,
        NgayXuat = x.NgayXuat,
        Kho = new Kho { TenKho = x.TenKho },
        NguoiTaoNavigation = new NhanVienKho { NguoiDung = new NguoiDung { HoTen = x.NguoiTaoTen } },
        DonHang = new DonHang
        {
            MaDonHang = x.MaDonHang,
            SoDonHang = x.SoDonHang,
            TenNguoiNhan = x.TenNguoiNhan,
            SdtNguoiNhan = x.SdtNguoiNhan,
            DiaChiGiaoHang = x.DiaChiGiaoHang
        },
        ChiTiets = x.ChiTiets.Select(c => new ChiTietPhieuXuat
        {
            MaSanPham = c.MaSanPham,
            SoLuong = c.SoLuong,
            SanPham = new SanPham
            {
                MaSanPham = c.MaSanPham,
                MaSKU = c.MaSKU,
                TenSanPham = c.TenSanPham
            }
        }).ToList()
    };

    private static LichSuTonKho ToLichSuTonKho(StockHistoryDto h) => new()
    {
        MaGiaoDichKho = h.MaGiaoDichKho,
        MaKho = h.MaKho,
        MaSanPham = h.MaSanPham,
        LoaiGiaoDich = h.LoaiGiaoDich,
        SoLuongThayDoi = h.SoLuongThayDoi,
        LoaiThamChieu = h.LoaiThamChieu,
        GhiChu = h.GhiChu,
        NgayTao = h.NgayTao,
        Kho = new Kho { MaKho = h.MaKho, TenKho = h.TenKho },
        SanPham = new SanPham { MaSanPham = h.MaSanPham, MaSKU = h.MaSKU, TenSanPham = h.TenSanPham },
        NguoiTaoNavigation = new NguoiDung { HoTen = h.NguoiTaoTen ?? "Hệ thống" }
    };
}
