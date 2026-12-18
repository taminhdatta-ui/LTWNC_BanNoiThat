/* =====================================================================
   07 - VIEW CHO TỪNG TRANG
   ===================================================================== */
USE QuanLyNoiThatDB;
GO

/* ---------- Trang KHÁCH HÀNG: danh sách sản phẩm đang bán ---------- */
CREATE OR ALTER VIEW dbo.vw_DanhMucSanPham
AS
SELECT  p.MaSanPham, p.MaSKU, p.TenSanPham, p.DuongDan,
        c.TenDanhMuc,
        p.ChatLieu, p.MauSac, p.GiaBan, p.PhanTramGiam, p.GiaBanCuoi,
        anh.DuongDanAnh                            AS AnhChinh,
        ISNULL(dg.SaoTrungBinh, 0)                 AS SaoTrungBinh,
        ISNULL(dg.SoDanhGia, 0)               AS SoDanhGia,
        ISNULL(tk.TongKhaDung, 0)            AS TongKhaDung,
        CASE WHEN ISNULL(tk.TongKhaDung, 0) > 0 THEN 1 ELSE 0 END AS ConHang
FROM dbo.SanPham p
JOIN dbo.DanhMuc c ON c.MaDanhMuc = p.MaDanhMuc AND c.HoatDong = 1
LEFT JOIN dbo.HinhAnhSanPham anh ON anh.MaSanPham = p.MaSanPham AND anh.LaAnhChinh = 1
OUTER APPLY (SELECT CAST(AVG(CAST(SoSao AS DECIMAL(3,2))) AS DECIMAL(3,2)) AS SaoTrungBinh, COUNT(*) AS SoDanhGia
             FROM dbo.DanhGia r WHERE r.MaSanPham = p.MaSanPham AND r.HienThi = 1) dg
OUTER APPLY (SELECT SUM(SoLuongKhaDung) AS TongKhaDung
             FROM dbo.TonKho i WHERE i.MaSanPham = p.MaSanPham) tk
WHERE p.TrangThai = 1;
GO

/* ---------- Trang KHÁCH HÀNG + ADMIN: tổng quan đơn hàng ---------- */
CREATE OR ALTER VIEW dbo.vw_TongQuanDonHang
AS
SELECT  o.MaDonHang, o.SoDonHang, o.MaKhachHang,
        u.HoTen AS TenKhachHang, u.SoDienThoai AS SdtKhachHang,
        o.TenNguoiNhan, o.DiaChiGiaoHang,
        o.TamTinh, o.TienGiam, o.PhiVanChuyen, o.TongTien,
        o.PhuongThucThanhToan, o.TrangThaiThanhToan, o.TrangThaiDon,
        CASE o.TrangThaiDon
            WHEN 0 THEN N'Chờ xác nhận' WHEN 1 THEN N'Đã xác nhận' WHEN 2 THEN N'Đang chuẩn bị hàng'
            WHEN 3 THEN N'Sẵn sàng giao' WHEN 4 THEN N'Đang giao'   WHEN 5 THEN N'Hoàn thành'
            WHEN 6 THEN N'Đã hủy'        WHEN 7 THEN N'Hoàn trả' END AS TenTrangThaiDon,
        d.MaGiaoHang, d.TrangThai AS TrangThaiGiao, d.MaNhanVienGiao,
        nvg.HoTen AS TenNhanVienGiao,
        o.NgayTao
FROM dbo.DonHang o
JOIN dbo.NguoiDung u ON u.MaNguoiDung = o.MaKhachHang
LEFT JOIN dbo.GiaoHang d ON d.MaDonHang = o.MaDonHang
LEFT JOIN dbo.NguoiDung nvg ON nvg.MaNguoiDung = d.MaNhanVienGiao;
GO

/* ---------- Trang ADMIN: doanh thu theo ngày (đơn hoàn thành) ---------- */
CREATE OR ALTER VIEW dbo.vw_DoanhThuTheoNgay
AS
SELECT  CAST(o.NgayTao AS DATE) AS NgayDat,
        COUNT(*)                  AS SoDon,
        SUM(o.TongTien)        AS DoanhThu,
        SUM(o.TienGiam)     AS TongGiamGia
FROM dbo.DonHang o
WHERE o.TrangThaiDon = 5
GROUP BY CAST(o.NgayTao AS DATE);
GO

/* ---------- Trang NHÂN VIÊN KHO: hàng sắp hết ---------- */
CREATE OR ALTER VIEW dbo.vw_HangSapHet
AS
SELECT  i.MaKho, w.TenKho,
        i.MaSanPham, p.MaSKU, p.TenSanPham,
        i.SoLuongTon, i.SoLuongGiuCho, i.SoLuongKhaDung, i.MucTonToiThieu
FROM dbo.TonKho i
JOIN dbo.Kho w ON w.MaKho = i.MaKho
JOIN dbo.SanPham   p ON p.MaSanPham   = i.MaSanPham
WHERE i.SoLuongKhaDung <= i.MucTonToiThieu;
GO

/* ---------- Trang NHÂN VIÊN KHO: đơn cần chuẩn bị / xuất kho ---------- */
CREATE OR ALTER VIEW dbo.vw_DonCanChuanBi
AS
SELECT  o.MaDonHang, o.SoDonHang, o.TrangThaiDon, o.NgayTao,
        ctdh.MaSanPham, ctdh.TenSanPham, ctdh.SoLuong,
        px.MaPhieuXuat, px.MaKho, px.TrangThai AS TrangThaiPhieuXuat
FROM dbo.DonHang o
JOIN dbo.ChiTietDonHang ctdh ON ctdh.MaDonHang = o.MaDonHang
LEFT JOIN dbo.PhieuXuatKho px ON px.MaDonHang = o.MaDonHang
WHERE o.TrangThaiDon IN (1, 2);
GO

/* ---------- Trang NHÂN VIÊN GIAO HÀNG: danh sách đơn được giao ---------- */
CREATE OR ALTER VIEW dbo.vw_DonCanGiao
AS
SELECT  d.MaGiaoHang, d.MaNhanVienGiao, d.TrangThai AS TrangThaiGiao,
        o.MaDonHang, o.SoDonHang,
        o.TenNguoiNhan, o.SdtNguoiNhan, o.DiaChiGiaoHang,
        o.TongTien, d.TienThuHo, d.DaThuHo,
        d.NgayGiaoDuKien, d.NgayPhanCong, d.NgayGiaoXong, d.LyDoThatBai
FROM dbo.GiaoHang d
JOIN dbo.DonHang o ON o.MaDonHang = d.MaDonHang
WHERE d.MaNhanVienGiao IS NOT NULL;
GO
