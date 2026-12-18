/* =====================================================================
   09 - DỮ LIỆU MẪU: ĐƠN HÀNG + LỊCH SỬ XUẤT NHẬP KHO
   Chạy SAU file 06 (và 08). Dữ liệu được tạo bằng chính các stored procedure
   của bạn (sp_DatHang, sp_CapNhatTrangThaiDon, sp_TaoPhieuXuat,
   sp_HoanTatPhieuXuat, sp_HoanTatPhieuNhap) nên luôn đúng luồng nghiệp vụ.
   Script chỉ chạy 1 lần: nếu đã có đơn hàng thì tự bỏ qua.
   ===================================================================== */
USE QuanLyNoiThatDB;
GO
SET NOCOUNT ON;

IF EXISTS (SELECT 1 FROM dbo.DonHang)
BEGIN
    PRINT N'Đã có đơn hàng trong CSDL, bỏ qua script 09.';
    RETURN;
END

/* ---------- Lấy các mã cần dùng ---------- */
DECLARE @k1    INT = (SELECT MaNguoiDung FROM dbo.NguoiDung WHERE Email = 'khach1@gmail.com');
DECLARE @k2    INT = (SELECT MaNguoiDung FROM dbo.NguoiDung WHERE Email = 'khach2@gmail.com');
DECLARE @admin INT = (SELECT MaNguoiDung FROM dbo.NguoiDung WHERE Email = 'admin@noithat.vn');
DECLARE @nv    INT = (SELECT MaNguoiDung FROM dbo.NguoiDung WHERE Email = 'kho1@noithat.vn');
DECLARE @kho   INT = (SELECT MaKho FROM dbo.NhanVienKho WHERE MaNguoiDung = @nv);
DECLARE @ncc   INT = (SELECT TOP 1 MaNhaCungCap FROM dbo.NhaCungCap ORDER BY MaNhaCungCap);

DECLARE @sf INT = (SELECT MaSanPham FROM dbo.SanPham WHERE MaSKU = 'SF-001');
DECLARE @ba INT = (SELECT MaSanPham FROM dbo.SanPham WHERE MaSKU = 'BA-001');
DECLARE @gn INT = (SELECT MaSanPham FROM dbo.SanPham WHERE MaSKU = 'GN-001');
DECLARE @tq INT = (SELECT MaSanPham FROM dbo.SanPham WHERE MaSKU = 'TQ-001');
DECLARE @bl INT = (SELECT MaSanPham FROM dbo.SanPham WHERE MaSKU = 'BL-001');

/* Khách 2 chưa có địa chỉ trong file 06 -> thêm 1 địa chỉ mặc định */
IF NOT EXISTS (SELECT 1 FROM dbo.DiaChi WHERE MaKhachHang = @k2)
    INSERT INTO dbo.DiaChi (MaKhachHang, TenNguoiNhan, SdtNguoiNhan, TinhThanh, QuanHuyen, PhuongXa, DiaChiCuThe, LaMacDinh)
    VALUES (@k2, N'Lê Thị Hoa', '0900000003', N'Đà Nẵng', N'Thanh Khê', N'Chính Gián', N'12 Hà Huy Tập', 1);

DECLARE @dc1 INT = (SELECT TOP 1 MaDiaChi FROM dbo.DiaChi WHERE MaKhachHang = @k1 ORDER BY LaMacDinh DESC, MaDiaChi);
DECLARE @dc2 INT = (SELECT TOP 1 MaDiaChi FROM dbo.DiaChi WHERE MaKhachHang = @k2 ORDER BY LaMacDinh DESC, MaDiaChi);
DECLARE @gh1 INT = (SELECT MaGioHang FROM dbo.GioHang WHERE MaKhachHang = @k1);
DECLARE @gh2 INT = (SELECT MaGioHang FROM dbo.GioHang WHERE MaKhachHang = @k2);

/* =====================================================================
   A. NHẬP KHO (tạo lịch sử RECEIPT + cộng tồn)
   ===================================================================== */
DECLARE @pn1 INT, @pn2 INT;

INSERT INTO dbo.PhieuNhapKho (SoPhieuNhap, MaNhaCungCap, MaKho, NguoiTao, GhiChu)
VALUES (LEFT(CONCAT('TMP', REPLACE(CONVERT(VARCHAR(36), NEWID()), '-', '')), 20), @ncc, @kho, @nv, N'Nhập hàng đợt 1');
SET @pn1 = SCOPE_IDENTITY();
UPDATE dbo.PhieuNhapKho
SET SoPhieuNhap = CONCAT('PN', FORMAT(SYSDATETIME(), 'yyMMdd'), RIGHT(CONCAT('00000', @pn1), 5))
WHERE MaPhieuNhap = @pn1;
INSERT INTO dbo.ChiTietPhieuNhap (MaPhieuNhap, MaSanPham, SoLuong, DonGiaNhap)
VALUES (@pn1, @sf, 10, 8000000), (@pn1, @ba, 5, 6500000);
EXEC dbo.sp_HoanTatPhieuNhap @MaPhieuNhap = @pn1, @MaNhanVienKho = @nv;

INSERT INTO dbo.PhieuNhapKho (SoPhieuNhap, MaNhaCungCap, MaKho, NguoiTao, GhiChu)
VALUES (LEFT(CONCAT('TMP', REPLACE(CONVERT(VARCHAR(36), NEWID()), '-', '')), 20), @ncc, @kho, @nv, N'Nhập hàng đợt 2');
SET @pn2 = SCOPE_IDENTITY();
UPDATE dbo.PhieuNhapKho
SET SoPhieuNhap = CONCAT('PN', FORMAT(SYSDATETIME(), 'yyMMdd'), RIGHT(CONCAT('00000', @pn2), 5))
WHERE MaPhieuNhap = @pn2;
INSERT INTO dbo.ChiTietPhieuNhap (MaPhieuNhap, MaSanPham, SoLuong, DonGiaNhap)
VALUES (@pn2, @gn, 8, 5200000), (@pn2, @tq, 6, 4300000);
EXEC dbo.sp_HoanTatPhieuNhap @MaPhieuNhap = @pn2, @MaNhanVienKho = @nv;

/* =====================================================================
   B. ĐƠN HÀNG ở nhiều trạng thái
   ===================================================================== */
DECLARE @d1 INT, @d2 INT, @d3 INT, @d4 INT, @d5 INT, @px3 INT, @px4 INT;

-- Đơn 1: Đã xác nhận (kho cần "Xác nhận chuẩn bị")
INSERT INTO dbo.ChiTietGioHang (MaGioHang, MaSanPham, SoLuong) VALUES (@gh1, @bl, 2), (@gh1, @ba, 1);
EXEC dbo.sp_DatHang @MaKhachHang = @k1, @MaDiaChi = @dc1, @PhuongThucThanhToan = 'COD',
                    @GhiChu = N'Đơn mẫu 1', @PhiVanChuyen = 0, @MaDonHang = @d1 OUTPUT;
EXEC dbo.sp_CapNhatTrangThaiDon @MaDonHang = @d1, @TrangThaiMoi = 1, @NguoiThayDoi = @admin;

-- Đơn 2: Đã xác nhận
INSERT INTO dbo.ChiTietGioHang (MaGioHang, MaSanPham, SoLuong) VALUES (@gh2, @tq, 1);
EXEC dbo.sp_DatHang @MaKhachHang = @k2, @MaDiaChi = @dc2, @PhuongThucThanhToan = 'BANK_TRANSFER',
                    @GhiChu = N'Đơn mẫu 2', @PhiVanChuyen = 0, @MaDonHang = @d2 OUTPUT;
EXEC dbo.sp_CapNhatTrangThaiDon @MaDonHang = @d2, @TrangThaiMoi = 1, @NguoiThayDoi = @admin;

-- Đơn 3: Đang chuẩn bị hàng (đã tạo phiếu xuất, chưa xuất kho)
INSERT INTO dbo.ChiTietGioHang (MaGioHang, MaSanPham, SoLuong) VALUES (@gh1, @sf, 1), (@gh1, @bl, 1);
EXEC dbo.sp_DatHang @MaKhachHang = @k1, @MaDiaChi = @dc1, @PhuongThucThanhToan = 'COD',
                    @GhiChu = N'Đơn mẫu 3', @PhiVanChuyen = 0, @MaDonHang = @d3 OUTPUT;
EXEC dbo.sp_CapNhatTrangThaiDon @MaDonHang = @d3, @TrangThaiMoi = 1, @NguoiThayDoi = @admin;
EXEC dbo.sp_TaoPhieuXuat @MaDonHang = @d3, @MaKho = @kho, @MaNhanVienKho = @nv, @MaPhieuXuat = @px3 OUTPUT;

-- Đơn 4: Sẵn sàng giao (đã xuất kho -> tạo lịch sử ISSUE, chờ quản trị phân công giao)
INSERT INTO dbo.ChiTietGioHang (MaGioHang, MaSanPham, SoLuong) VALUES (@gh2, @gn, 1), (@gh2, @ba, 2);
EXEC dbo.sp_DatHang @MaKhachHang = @k2, @MaDiaChi = @dc2, @PhuongThucThanhToan = 'COD',
                    @GhiChu = N'Đơn mẫu 4', @PhiVanChuyen = 0, @MaDonHang = @d4 OUTPUT;
EXEC dbo.sp_CapNhatTrangThaiDon @MaDonHang = @d4, @TrangThaiMoi = 1, @NguoiThayDoi = @admin;
EXEC dbo.sp_TaoPhieuXuat @MaDonHang = @d4, @MaKho = @kho, @MaNhanVienKho = @nv, @MaPhieuXuat = @px4 OUTPUT;
EXEC dbo.sp_HoanTatPhieuXuat @MaPhieuXuat = @px4, @MaNhanVienKho = @nv;

-- Đơn 5: Chờ xác nhận (quản trị chưa xác nhận -> KHÔNG hiện ở trang kho, dùng để kiểm tra lọc)
INSERT INTO dbo.ChiTietGioHang (MaGioHang, MaSanPham, SoLuong) VALUES (@gh1, @tq, 1);
EXEC dbo.sp_DatHang @MaKhachHang = @k1, @MaDiaChi = @dc1, @PhuongThucThanhToan = 'COD',
                    @GhiChu = N'Đơn mẫu 5', @PhiVanChuyen = 0, @MaDonHang = @d5 OUTPUT;

/* =====================================================================
   C. MỘT DÒNG HÀNG LỖI (hệ thống chưa có bảng riêng nên ghi vào LichSuTonKho,
      LoaiThamChieu = 'DEFECT'; web dùng dòng này cho trang "Hàng lỗi / hỏng")
   ===================================================================== */
UPDATE dbo.TonKho SET SoLuongTon = SoLuongTon - 1, NgayCapNhat = SYSDATETIME()
WHERE MaKho = @kho AND MaSanPham = @sf;
INSERT INTO dbo.LichSuTonKho (MaKho, MaSanPham, LoaiGiaoDich, SoLuongThayDoi, LoaiThamChieu, NguoiTao, GhiChu)
VALUES (@kho, @sf, 'ADJUST', -1, 'DEFECT', @nv, N'Hàng lỗi: Rách vải khi vận chuyển | Xử lý: Chờ xử lý');

/* =====================================================================
   D. ĐẶT NGƯỠNG TỒN TỐI THIỂU CAO HƠN ĐỂ CÓ "CẢNH BÁO TỒN THẤP" MINH HỌA
   (khả dụng <= mức tối thiểu là tồn thấp, giống view vw_HangSapHet)
   ===================================================================== */
UPDATE dbo.TonKho SET MucTonToiThieu = 30 WHERE MaKho = @kho AND MaSanPham = @tq;
UPDATE dbo.TonKho SET MucTonToiThieu = 25 WHERE MaKho = @kho AND MaSanPham = @bl;

/* ---------- Kết quả kiểm tra ---------- */
SELECT N'Đơn hàng theo trạng thái' AS NoiDung, TrangThaiDon, COUNT(*) AS SoLuong
FROM dbo.DonHang GROUP BY TrangThaiDon ORDER BY TrangThaiDon;

SELECT N'Lịch sử tồn kho' AS NoiDung, LoaiGiaoDich, COUNT(*) AS SoDong
FROM dbo.LichSuTonKho GROUP BY LoaiGiaoDich;

SELECT p.MaSKU, p.TenSanPham, t.SoLuongTon, t.SoLuongGiuCho, t.SoLuongKhaDung, t.MucTonToiThieu
FROM dbo.TonKho t JOIN dbo.SanPham p ON p.MaSanPham = t.MaSanPham ORDER BY p.MaSKU;
GO