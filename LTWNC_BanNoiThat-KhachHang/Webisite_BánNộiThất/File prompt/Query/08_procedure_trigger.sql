/* =====================================================================
   08 - TRIGGER + STORED PROCEDURE NGHIỆP VỤ
   Luồng:  Khách đặt (sp_DatHang) -> QuanTri xác nhận (sp_CapNhatTrangThaiDon)
        -> Kho tạo phiếu xuất (sp_TaoPhieuXuat) -> Kho xuất hàng (sp_HoanTatPhieuXuat)
        -> QuanTri phân công (sp_PhanCongGiaoHang) -> NhanVienGiaoHang cập nhật (sp_CapNhatTrangThaiGiao)
   Kho nhập hàng: sp_HoanTatPhieuNhap
   ===================================================================== */
USE QuanLyNoiThatDB;
GO

/* =====================================================================
   TRIGGER: đảm bảo hồ sơ khớp với vai trò của tài khoản
   ===================================================================== */
CREATE OR ALTER TRIGGER dbo.trg_KhachHang_KiemTraVaiTro
ON dbo.KhachHang AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted i
               JOIN dbo.NguoiDung u ON u.MaNguoiDung = i.MaNguoiDung
               JOIN dbo.VaiTro r ON r.MaVaiTro = u.MaVaiTro
               WHERE r.TenVaiTro <> N'KhachHang')
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50010, N'Tài khoản không có vai trò Khách hàng.', 1;
    END
END
GO

CREATE OR ALTER TRIGGER dbo.trg_NhanVienGiaoHang_KiemTraVaiTro
ON dbo.NhanVienGiaoHang AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted i
               JOIN dbo.NguoiDung u ON u.MaNguoiDung = i.MaNguoiDung
               JOIN dbo.VaiTro r ON r.MaVaiTro = u.MaVaiTro
               WHERE r.TenVaiTro <> N'NhanVienGiaoHang')
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50011, N'Tài khoản không có vai trò Nhân viên giao hàng.', 1;
    END
END
GO

CREATE OR ALTER TRIGGER dbo.trg_NhanVienKho_KiemTraVaiTro
ON dbo.NhanVienKho AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted i
               JOIN dbo.NguoiDung u ON u.MaNguoiDung = i.MaNguoiDung
               JOIN dbo.VaiTro r ON r.MaVaiTro = u.MaVaiTro
               WHERE r.TenVaiTro <> N'NhanVienKho')
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50012, N'Tài khoản không có vai trò Nhân viên kho.', 1;
    END
END
GO

/* Chỉ admin mới được xác nhận đơn */
CREATE OR ALTER TRIGGER dbo.trg_DonHang_XacNhanBoiQuanTri
ON dbo.DonHang AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM inserted i
               JOIN dbo.NguoiDung u ON u.MaNguoiDung = i.NguoiXacNhan
               JOIN dbo.VaiTro r ON r.MaVaiTro = u.MaVaiTro
               WHERE i.NguoiXacNhan IS NOT NULL AND r.TenVaiTro <> N'QuanTri')
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50013, N'Chỉ quản trị viên mới được xác nhận đơn hàng.', 1;
    END
END
GO

/* =====================================================================
   KHÁCH HÀNG: đặt hàng từ giỏ hàng
   ===================================================================== */
CREATE OR ALTER PROCEDURE dbo.sp_DatHang
    @MaKhachHang    INT,
    @MaDiaChi     INT,
    @PhuongThucThanhToan VARCHAR(20),
    @MaCode    VARCHAR(30)   = NULL,
    @GhiChu          NVARCHAR(500) = NULL,
    @PhiVanChuyen   DECIMAL(18,2) = 0,
    @MaDonHang       INT           OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRAN;

        DECLARE @MaGioHang INT = (SELECT MaGioHang FROM dbo.GioHang WHERE MaKhachHang = @MaKhachHang);
        IF @MaGioHang IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.ChiTietGioHang WHERE MaGioHang = @MaGioHang)
            THROW 50001, N'Giỏ hàng trống.', 1;

        -- Lấy địa chỉ (phải thuộc về khách)
        DECLARE @NguoiNhan NVARCHAR(100), @Sdt VARCHAR(15), @DiaChiGiao NVARCHAR(500);
        SELECT @NguoiNhan = TenNguoiNhan, @Sdt = SdtNguoiNhan,
               @DiaChiGiao = CONCAT(DiaChiCuThe, N', ', PhuongXa, N', ', QuanHuyen, N', ', TinhThanh)
        FROM dbo.DiaChi WHERE MaDiaChi = @MaDiaChi AND MaKhachHang = @MaKhachHang;
        IF @NguoiNhan IS NULL
            THROW 50002, N'Địa chỉ giao hàng không hợp lệ.', 1;

        -- Kiểm tra sản phẩm còn bán và đủ tồn kho (tổng các kho)
        IF EXISTS (
            SELECT 1
            FROM dbo.ChiTietGioHang ctgh
            JOIN dbo.SanPham p ON p.MaSanPham = ctgh.MaSanPham
            LEFT JOIN (SELECT MaSanPham, SUM(SoLuongKhaDung) AS KhaDung
                       FROM dbo.TonKho GROUP BY MaSanPham) s ON s.MaSanPham = ctgh.MaSanPham
            WHERE ctgh.MaGioHang = @MaGioHang AND (p.TrangThai <> 1 OR ISNULL(s.KhaDung, 0) < ctgh.SoLuong))
            THROW 50003, N'Có sản phẩm ngừng bán hoặc không đủ tồn kho.', 1;

        DECLARE @TamTinh DECIMAL(18,2) =
            (SELECT SUM(ctgh.SoLuong * p.GiaBanCuoi)
             FROM dbo.ChiTietGioHang ctgh JOIN dbo.SanPham p ON p.MaSanPham = ctgh.MaSanPham
             WHERE ctgh.MaGioHang = @MaGioHang);

        -- Áp mã giảm giá
        DECLARE @MaKhuyenMai INT = NULL, @TienGiam DECIMAL(18,2) = 0;
        IF @MaCode IS NOT NULL
        BEGIN
            DECLARE @LoaiGiam VARCHAR(10), @GiaTriGiam DECIMAL(18,2), @GiamToiDa DECIMAL(18,2);
            SELECT @MaKhuyenMai = MaKhuyenMai, @LoaiGiam = LoaiGiam, @GiaTriGiam = GiaTriGiam, @GiamToiDa = GiamToiDa
            FROM dbo.KhuyenMai
            WHERE MaCode = @MaCode AND HoatDong = 1
              AND SYSDATETIME() BETWEEN NgayBatDau AND NgayKetThuc
              AND DonToiThieu <= @TamTinh
              AND (GioiHanSuDung IS NULL OR DaSuDung < GioiHanSuDung);
            IF @MaKhuyenMai IS NULL
                THROW 50004, N'Mã giảm giá không hợp lệ hoặc đã hết hạn.', 1;

            SET @TienGiam = CASE WHEN @LoaiGiam = 'PERCENT' THEN ROUND(@TamTinh * @GiaTriGiam / 100, 0) ELSE @GiaTriGiam END;
            IF @GiamToiDa IS NOT NULL AND @TienGiam > @GiamToiDa SET @TienGiam = @GiamToiDa;
            IF @TienGiam > @TamTinh SET @TienGiam = @TamTinh;

            UPDATE dbo.KhuyenMai SET DaSuDung = DaSuDung + 1 WHERE MaKhuyenMai = @MaKhuyenMai;
        END

        DECLARE @SoDonHang VARCHAR(20) = CONCAT('DH', FORMAT(SYSDATETIME(), 'yyMMdd'),
                                           RIGHT(CONCAT('00000', NEXT VALUE FOR dbo.SeqMaDonHang), 5));

        INSERT INTO dbo.DonHang (SoDonHang, MaKhachHang, MaKhuyenMai, TenNguoiNhan, SdtNguoiNhan, DiaChiGiaoHang,
                                TamTinh, TienGiam, PhiVanChuyen, TongTien, PhuongThucThanhToan, GhiChu)
        VALUES (@SoDonHang, @MaKhachHang, @MaKhuyenMai, @NguoiNhan, @Sdt, @DiaChiGiao,
                @TamTinh, @TienGiam, @PhiVanChuyen, @TamTinh - @TienGiam + @PhiVanChuyen, @PhuongThucThanhToan, @GhiChu);
        SET @MaDonHang = SCOPE_IDENTITY();

        INSERT INTO dbo.ChiTietDonHang (MaDonHang, MaSanPham, TenSanPham, SoLuong, DonGia)
        SELECT @MaDonHang, p.MaSanPham, p.TenSanPham, ctgh.SoLuong, p.GiaBanCuoi
        FROM dbo.ChiTietGioHang ctgh JOIN dbo.SanPham p ON p.MaSanPham = ctgh.MaSanPham
        WHERE ctgh.MaGioHang = @MaGioHang;

        INSERT INTO dbo.ThanhToan (MaDonHang, PhuongThucThanhToan, SoTien)
        VALUES (@MaDonHang, @PhuongThucThanhToan, @TamTinh - @TienGiam + @PhiVanChuyen);

        INSERT INTO dbo.LichSuTrangThaiDonHang (MaDonHang, TrangThaiCu, TrangThaiMoi, NguoiThayDoi, GhiChu)
        VALUES (@MaDonHang, NULL, 0, @MaKhachHang, N'Khách đặt hàng');

        DELETE FROM dbo.ChiTietGioHang WHERE MaGioHang = @MaGioHang;
        UPDATE dbo.GioHang SET NgayCapNhat = SYSDATETIME() WHERE MaGioHang = @MaGioHang;

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

/* =====================================================================
   ADMIN / HỆ THỐNG: đổi trạng thái đơn hàng (kiểm tra luồng hợp lệ)
   Hủy chỉ được khi đơn ở trạng thái 0 hoặc 1.
   ===================================================================== */
CREATE OR ALTER PROCEDURE dbo.sp_CapNhatTrangThaiDon
    @MaDonHang   INT,
    @TrangThaiMoi TINYINT,
    @NguoiThayDoi INT,
    @GhiChu      NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @TuMoGiaoDich BIT = IIF(@@TRANCOUNT = 0, 1, 0);
    BEGIN TRY
        IF @TuMoGiaoDich = 1 BEGIN TRAN;

        DECLARE @TrangThaiCu TINYINT, @MaKhuyenMai INT;
        SELECT @TrangThaiCu = TrangThaiDon, @MaKhuyenMai = MaKhuyenMai
        FROM dbo.DonHang WITH (UPDLOCK, ROWLOCK) WHERE MaDonHang = @MaDonHang;
        IF @TrangThaiCu IS NULL THROW 50020, N'Không tìm thấy đơn hàng.', 1;

        IF NOT EXISTS (SELECT 1
                       FROM (VALUES (0,1),(0,6),(1,2),(1,6),(2,3),(3,4),(4,5),(4,7)) t(F, N)
                       WHERE t.F = @TrangThaiCu AND t.N = @TrangThaiMoi)
            THROW 50021, N'Chuyển trạng thái đơn hàng không hợp lệ.', 1;

        IF @TrangThaiMoi = 6 AND @GhiChu IS NULL
            THROW 50022, N'Cần nhập lý do hủy đơn.', 1;

        UPDATE dbo.DonHang
        SET TrangThaiDon  = @TrangThaiMoi,
            LyDoHuy = CASE WHEN @TrangThaiMoi = 6 THEN @GhiChu ELSE LyDoHuy END,
            NguoiXacNhan  = CASE WHEN @TrangThaiMoi = 1 THEN @NguoiThayDoi ELSE NguoiXacNhan END,
            NgayCapNhat    = SYSDATETIME()
        WHERE MaDonHang = @MaDonHang;

        -- Hủy đơn: hoàn lại lượt dùng mã giảm giá
        IF @TrangThaiMoi = 6 AND @MaKhuyenMai IS NOT NULL
            UPDATE dbo.KhuyenMai SET DaSuDung = DaSuDung - 1 WHERE MaKhuyenMai = @MaKhuyenMai AND DaSuDung > 0;

        INSERT INTO dbo.LichSuTrangThaiDonHang (MaDonHang, TrangThaiCu, TrangThaiMoi, NguoiThayDoi, GhiChu)
        VALUES (@MaDonHang, @TrangThaiCu, @TrangThaiMoi, @NguoiThayDoi, @GhiChu);

        IF @TuMoGiaoDich = 1 COMMIT;
    END TRY
    BEGIN CATCH
        IF @TuMoGiaoDich = 1 AND @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

/* =====================================================================
   NHÂN VIÊN KHO: hoàn tất phiếu nhập -> cộng tồn kho
   ===================================================================== */
CREATE OR ALTER PROCEDURE dbo.sp_HoanTatPhieuNhap
    @MaPhieuNhap INT,
    @MaNhanVienKho   INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRAN;

        DECLARE @MaKho INT;
        SELECT @MaKho = MaKho FROM dbo.PhieuNhapKho WITH (UPDLOCK) WHERE MaPhieuNhap = @MaPhieuNhap AND TrangThai = 0;
        IF @MaKho IS NULL THROW 50030, N'Phiếu nhập không tồn tại hoặc không ở trạng thái Nháp.', 1;

        IF NOT EXISTS (SELECT 1 FROM dbo.NhanVienKho WHERE MaNguoiDung = @MaNhanVienKho AND MaKho = @MaKho)
            THROW 50031, N'Nhân viên không thuộc kho của phiếu nhập.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.ChiTietPhieuNhap WHERE MaPhieuNhap = @MaPhieuNhap)
            THROW 50032, N'Phiếu nhập chưa có chi tiết.', 1;

        MERGE dbo.TonKho AS t
        USING (SELECT MaSanPham, SoLuong FROM dbo.ChiTietPhieuNhap WHERE MaPhieuNhap = @MaPhieuNhap) AS s
            ON t.MaKho = @MaKho AND t.MaSanPham = s.MaSanPham
        WHEN MATCHED THEN
            UPDATE SET SoLuongTon = t.SoLuongTon + s.SoLuong, NgayCapNhat = SYSDATETIME()
        WHEN NOT MATCHED THEN
            INSERT (MaKho, MaSanPham, SoLuongTon) VALUES (@MaKho, s.MaSanPham, s.SoLuong);

        INSERT INTO dbo.LichSuTonKho (MaKho, MaSanPham, LoaiGiaoDich, SoLuongThayDoi, LoaiThamChieu, MaThamChieu, NguoiTao, GhiChu)
        SELECT @MaKho, MaSanPham, 'RECEIPT', SoLuong, 'STOCK_RECEIPT', @MaPhieuNhap, @MaNhanVienKho, N'Nhập kho'
        FROM dbo.ChiTietPhieuNhap WHERE MaPhieuNhap = @MaPhieuNhap;

        UPDATE dbo.PhieuNhapKho
        SET TrangThai = 1, NgayHoanTat = SYSDATETIME(),
            TongTien = (SELECT SUM(ThanhTien) FROM dbo.ChiTietPhieuNhap WHERE MaPhieuNhap = @MaPhieuNhap)
        WHERE MaPhieuNhap = @MaPhieuNhap;

        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO


