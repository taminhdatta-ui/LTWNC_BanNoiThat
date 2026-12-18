using Website_BánNộiThất.Models.Api.Kho;
using Website_BánNộiThất.Models.Entities;

namespace Website_BánNộiThất.Helpers;

public static class WarehouseMapper
{
    public static string GetProductImage(SanPham? sp) =>
        sp?.HinhAnhs.FirstOrDefault(h => h.LaAnhChinh)?.DuongDanAnh
        ?? $"/images/products/{sp?.MaSKU ?? "SF-001"}.jpg";

    public static InventoryItemDto MapInventory(TonKho t) => new()
    {
        MaKho = t.MaKho,
        TenKho = t.Kho?.TenKho ?? "Kho trung tâm",
        MaSanPham = t.MaSanPham,
        MaDanhMuc = t.SanPham?.MaDanhMuc ?? 0,
        MaSKU = t.SanPham?.MaSKU ?? "—",
        TenSanPham = t.SanPham?.TenSanPham ?? "Sản phẩm",
        TenDanhMuc = t.SanPham?.DanhMuc?.TenDanhMuc ?? "",
        ChatLieu = t.SanPham?.ChatLieu,
        MauSac = t.SanPham?.MauSac,
        AnhChinh = GetProductImage(t.SanPham),
        GiaBanCuoi = t.SanPham?.GiaBanCuoi ?? 0,
        SoLuongTon = t.SoLuongTon,
        SoLuongGiuCho = t.SoLuongGiuCho,
        SoLuongKhaDung = t.SoLuongKhaDung,
        MucTonToiThieu = t.MucTonToiThieu,
        NgayCapNhat = t.NgayCapNhat
    };

    public static OrderSummaryDto MapOrder(DonHang o) => new()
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
        MaPhieuXuat = o.PhieuXuatKho?.MaPhieuXuat,
        SoPhieuXuat = o.PhieuXuatKho?.SoPhieuXuat,
        TrangThaiPhieuXuat = o.PhieuXuatKho?.TrangThai,
        ChiTiets = o.ChiTiets.Select(c => new OrderLineDto
        {
            MaSanPham = c.MaSanPham,
            MaSKU = c.SanPham?.MaSKU ?? "",
            TenSanPham = c.TenSanPham,
            AnhChinh = GetProductImage(c.SanPham),
            SoLuong = c.SoLuong,
            DonGia = c.DonGia,
            ThanhTien = c.ThanhTien
        }).ToList()
    };

    public static ImportReceiptDto MapImport(PhieuNhapKho pn) => new()
    {
        MaPhieuNhap = pn.MaPhieuNhap,
        SoPhieuNhap = pn.SoPhieuNhap,
        TenNhaCungCap = pn.NhaCungCap?.TenNhaCungCap ?? "—",
        TenKho = pn.Kho?.TenKho ?? "Kho Đà Nẵng",
        NguoiTaoTen = pn.NguoiTaoNavigation?.NguoiDung?.HoTen ?? "Nhân viên kho",
        TrangThai = pn.TrangThai,
        TongTien = pn.TongTien,
        GhiChu = pn.GhiChu,
        NgayTao = pn.NgayTao,
        NgayHoanTat = pn.NgayHoanTat,
        ChiTiets = pn.ChiTiets.Select(c => new ImportItemDto
        {
            MaChiTiet = c.MaChiTiet,
            MaSanPham = c.MaSanPham,
            MaSKU = c.SanPham?.MaSKU ?? "",
            TenSanPham = c.SanPham?.TenSanPham ?? "—",
            SoLuong = c.SoLuong,
            DonGiaNhap = c.DonGiaNhap,
            ThanhTien = c.SoLuong * c.DonGiaNhap
        }).ToList()
    };

    public static ExportSlipDto MapExport(PhieuXuatKho px) => new()
    {
        MaPhieuXuat = px.MaPhieuXuat,
        SoPhieuXuat = px.SoPhieuXuat,
        MaDonHang = px.MaDonHang,
        SoDonHang = px.DonHang?.SoDonHang ?? "—",
        TenNguoiNhan = px.DonHang?.TenNguoiNhan ?? "",
        SdtNguoiNhan = px.DonHang?.SdtNguoiNhan ?? "",
        DiaChiGiaoHang = px.DonHang?.DiaChiGiaoHang ?? "",
        TenKho = px.Kho?.TenKho ?? "Kho Đà Nẵng",
        NguoiTaoTen = px.NguoiTaoNavigation?.NguoiDung?.HoTen ?? "Nhân viên kho",
        TrangThai = px.TrangThai,
        GhiChu = px.GhiChu,
        NgayTao = px.NgayTao,
        NgayXuat = px.NgayXuat,
        ChiTiets = px.ChiTiets.Select(c => new ExportItemDto
        {
            MaSanPham = c.MaSanPham,
            MaSKU = c.SanPham?.MaSKU ?? "",
            TenSanPham = c.SanPham?.TenSanPham ?? "—",
            SoLuong = c.SoLuong
        }).ToList()
    };

    public static StockHistoryDto MapHistory(LichSuTonKho l) => new()
    {
        MaGiaoDichKho = l.MaGiaoDichKho,
        MaKho = l.MaKho,
        TenKho = l.Kho?.TenKho ?? "",
        MaSanPham = l.MaSanPham,
        MaSKU = l.SanPham?.MaSKU ?? "",
        TenSanPham = l.SanPham?.TenSanPham ?? "",
        LoaiGiaoDich = l.LoaiGiaoDich,
        SoLuongThayDoi = l.SoLuongThayDoi,
        LoaiThamChieu = l.LoaiThamChieu,
        NguoiTaoTen = l.NguoiTaoNavigation?.HoTen ?? "Hệ thống",
        GhiChu = l.GhiChu,
        NgayTao = l.NgayTao
    };

    public static DefectRowDto ParseDefectRow(LichSuTonKho l)
    {
        string raw = l.GhiChu ?? "Hàng lỗi / hỏng";
        string lyDo = raw;
        string huongXuLy = "Chờ phân loại";

        if (raw.StartsWith("[Hàng lỗi]", StringComparison.OrdinalIgnoreCase))
        {
            var body = raw["[Hàng lỗi]".Length..].Trim();
            var parts = body.Split('|', StringSplitOptions.TrimEntries);
            foreach (var part in parts)
            {
                if (part.StartsWith("Lý do:", StringComparison.OrdinalIgnoreCase))
                    lyDo = part["Lý do:".Length..].Trim();
                else if (part.StartsWith("Xử lý:", StringComparison.OrdinalIgnoreCase))
                    huongXuLy = part["Xử lý:".Length..].Trim();
                else
                    lyDo += $" ({part})";
            }
        }

        bool done = l.LoaiThamChieu == "DEFECT_DONE";
        return new DefectRowDto
        {
            MaGiaoDichKho = l.MaGiaoDichKho,
            Code = $"LH-{l.MaGiaoDichKho}",
            MaKho = l.MaKho,
            MaSanPham = l.MaSanPham,
            MaSKU = l.SanPham?.MaSKU ?? "—",
            TenSanPham = l.SanPham?.TenSanPham ?? "Sản phẩm",
            AnhChinh = GetProductImage(l.SanPham),
            SoLuong = Math.Abs(l.SoLuongThayDoi),
            LyDo = lyDo,
            HuongXuLy = huongXuLy,
            TrangThai = done ? "Đã hoàn tất" : "Chờ xử lý",
            DaHoanTat = done,
            NguoiTaoTen = l.NguoiTaoNavigation?.HoTen,
            NgayTao = l.NgayTao
        };
    }
}
