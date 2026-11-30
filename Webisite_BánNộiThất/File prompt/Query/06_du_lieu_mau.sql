/* =====================================================================
   06 - DỮ LIỆU MẪU (chạy sau 02 -> 05)
   Lưu ý: MatKhauMaHoa chỉ là giá trị giả, ứng dụng thật phải băm bằng bcrypt/argon2.
   ===================================================================== */
USE QuanLyNoiThatDB;
GO

/* ---- VaiTro ---- */
INSERT INTO dbo.VaiTro (TenVaiTro, MoTa) VALUES
    (N'QuanTri',          N'Quản trị hệ thống'),
    (N'KhachHang',       N'Khách hàng'),
    (N'NhanVienGiaoHang',        N'Nhân viên giao hàng'),
    (N'NhanVienKho', N'Nhân viên quản lý kho');
GO

/* ---- NguoiDung ---- */
DECLARE @VT_QuanTri INT = (SELECT MaVaiTro FROM dbo.VaiTro WHERE TenVaiTro = N'QuanTri');
DECLARE @VT_KhachHang   INT = (SELECT MaVaiTro FROM dbo.VaiTro WHERE TenVaiTro = N'KhachHang');
DECLARE @VT_GiaoHang  INT = (SELECT MaVaiTro FROM dbo.VaiTro WHERE TenVaiTro = N'NhanVienGiaoHang');
DECLARE @VT_Kho    INT = (SELECT MaVaiTro FROM dbo.VaiTro WHERE TenVaiTro = N'NhanVienKho');

INSERT INTO dbo.NguoiDung (MaVaiTro, Email, MatKhauMaHoa, HoTen, SoDienThoai) VALUES
    (@VT_QuanTri, 'admin@noithat.vn',   'HASH_PLACEHOLDER', N'Nguyễn Quản Trị',  '0900000001'),
    (@VT_KhachHang,   'khach1@gmail.com',   'HASH_PLACEHOLDER', N'Trần Văn Khách',   '0900000002'),
    (@VT_KhachHang,   'khach2@gmail.com',   'HASH_PLACEHOLDER', N'Lê Thị Hoa',       '0900000003'),
    (@VT_GiaoHang,  'shipper1@noithat.vn','HASH_PLACEHOLDER', N'Phạm Văn Giao',    '0900000004'),
    (@VT_Kho,    'kho1@noithat.vn',    'HASH_PLACEHOLDER', N'Võ Thị Kho',       '0900000005');
GO

/* ---- Kho & hồ sơ nhân viên ---- */
INSERT INTO dbo.Kho (TenKho, DiaChi, SoDienThoai) VALUES
    (N'Kho Đà Nẵng', N'123 Nguyễn Văn Linh, Hải Châu, Đà Nẵng', '02363000001');
GO

INSERT INTO dbo.KhachHang (MaNguoiDung, GioiTinh)
SELECT MaNguoiDung, 'M' FROM dbo.NguoiDung WHERE Email = 'khach1@gmail.com';
INSERT INTO dbo.KhachHang (MaNguoiDung, GioiTinh)
SELECT MaNguoiDung, 'F' FROM dbo.NguoiDung WHERE Email = 'khach2@gmail.com';

INSERT INTO dbo.NhanVienGiaoHang (MaNguoiDung, MaNhanVien, LoaiXe, BienSoXe)
SELECT MaNguoiDung, 'SHP001', N'Xe tải nhỏ', '43C-123.45' FROM dbo.NguoiDung WHERE Email = 'shipper1@noithat.vn';

INSERT INTO dbo.NhanVienKho (MaNguoiDung, MaNhanVien, MaKho, ChucVu)
SELECT u.MaNguoiDung, 'WHS001', w.MaKho, N'Thủ kho'
FROM dbo.NguoiDung u CROSS JOIN dbo.Kho w
WHERE u.Email = 'kho1@noithat.vn' AND w.TenKho = N'Kho Đà Nẵng';
GO

/* ---- Địa chỉ & giỏ hàng ---- */
INSERT INTO dbo.DiaChi (MaKhachHang, TenNguoiNhan, SdtNguoiNhan, TinhThanh, QuanHuyen, PhuongXa, DiaChiCuThe, LaMacDinh)
SELECT MaNguoiDung, N'Trần Văn Khách', '0900000002', N'Đà Nẵng', N'Hải Châu', N'Thạch Thang', N'45 Lê Duẩn', 1
FROM dbo.NguoiDung WHERE Email = 'khach1@gmail.com';

INSERT INTO dbo.GioHang (MaKhachHang) SELECT MaNguoiDung FROM dbo.KhachHang;
GO

/* ---- Nhà cung cấp, danh mục ---- */
INSERT INTO dbo.NhaCungCap (TenNhaCungCap, NguoiLienHe, SoDienThoai, Email, DiaChi) VALUES
    (N'Công ty Gỗ Việt', N'Hoàng Minh', '0911222333', 'sales@gogviet.vn', N'KCN Hòa Khánh, Đà Nẵng');

INSERT INTO dbo.DanhMuc (TenDanhMuc, DuongDan, ThuTuHienThi) VALUES
    (N'Sofa',          'sofa',          1),
    (N'Bàn ăn',        'ban-an',        2),
    (N'Giường ngủ',    'giuong-ngu',    3),
    (N'Tủ quần áo',    'tu-quan-ao',    4),
    (N'Bàn làm việc',  'ban-lam-viec',  5);
GO

/* ---- Sản phẩm ---- */
DECLARE @NhaCungCapMau INT = (SELECT TOP 1 MaNhaCungCap FROM dbo.NhaCungCap);

INSERT INTO dbo.SanPham (MaDanhMuc, MaNhaCungCap, MaSKU, TenSanPham, DuongDan, ChatLieu, MauSac, ChieuDaiCm, ChieuRongCm, ChieuCaoCm, CanNangKg, GiaNhap, GiaBan, PhanTramGiam)
SELECT c.MaDanhMuc, @NhaCungCapMau, v.MaSKU, v.Ten, v.DuongDan, v.ChatLieu, v.MauSac, v.L, v.W, v.H, v.Kg, v.GiaVon, v.GiaBan, v.Giam
FROM (VALUES
    ('sofa',         'SF-001', N'Sofa góc chữ L Milano',      'sofa-goc-l-milano',     N'Vải nỉ, khung gỗ sồi', N'Xám',    280, 160, 85, 75, 8000000, 12500000, 10),
    ('ban-an',       'BA-001', N'Bàn ăn 6 ghế Oslo',          'ban-an-6-ghe-oslo',     N'Gỗ óc chó',            N'Nâu',    180,  90, 75, 60, 6500000,  9800000,  5),
    ('giuong-ngu',   'GN-001', N'Giường ngủ 1m8 Nordic',      'giuong-ngu-1m8-nordic', N'Gỗ sồi',               N'Trắng',  200, 180, 100, 55, 5200000, 8200000,  0),
    ('tu-quan-ao',   'TQ-001', N'Tủ quần áo 3 cánh Hana',     'tu-quan-ao-3-canh-hana',N'MDF chống ẩm',         N'Be',     160,  55, 200, 90, 4300000, 6900000,  0),
    ('ban-lam-viec', 'BL-001', N'Bàn làm việc chân sắt Loft', 'ban-lam-viec-loft',     N'Gỗ ghép + sắt',        N'Đen',    120,  60, 75, 25, 1200000,  2300000, 15)
) v(DuongDanDanhMuc, MaSKU, Ten, DuongDan, ChatLieu, MauSac, L, W, H, Kg, GiaVon, GiaBan, Giam)
JOIN dbo.DanhMuc c ON c.DuongDan = v.DuongDanDanhMuc;
GO

INSERT INTO dbo.HinhAnhSanPham (MaSanPham, DuongDanAnh, LaAnhChinh, ThuTuHienThi)
SELECT MaSanPham, CONCAT('/images/products/', MaSKU, '.jpg'), 1, 0 FROM dbo.SanPham;
GO

/* ---- Tồn kho ban đầu ---- */
INSERT INTO dbo.TonKho (MaKho, MaSanPham, SoLuongTon, MucTonToiThieu)
SELECT w.MaKho, p.MaSanPham, 20, 5
FROM dbo.Kho w CROSS JOIN dbo.SanPham p;
GO

/* ---- Mã giảm giá ---- */
INSERT INTO dbo.KhuyenMai (MaCode, MoTa, LoaiGiam, GiaTriGiam, GiamToiDa, DonToiThieu, NgayBatDau, NgayKetThuc, GioiHanSuDung)
VALUES ('WELCOME10', N'Giảm 10% đơn đầu tiên', 'PERCENT', 10, 1000000, 2000000, '2026-01-01', '2027-12-31', 1000);
GO
